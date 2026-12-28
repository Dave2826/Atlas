using Microsoft.AspNetCore.Authorization;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class SaleController : StoreController
{
    public SaleController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index() =>
        View(await Db.Sales.Include(s => s.Customer).Include(s => s.User).Include(s => s.SaleDetails)
            .OrderByDescending(s => s.SaleId).Take(50).ToListAsync());

    public async Task<IActionResult> New(string? pieces, int? order, int? customerId)
    {
        var special = await OrderAsync(order);
        var ids = ParseIds(pieces);

        if (special?.ProductPieceId is int linked && !ids.Contains(linked))
        {
            var piece = (await Store.PiecesAsync(new[] { linked })).Single();

            if (piece.Status == PieceStatus.Available || linked == await Store.HeldPieceAsync(special))
                ids.Add(linked);
            else
                TempData["ErrorMessage"] = "La prenda de este pedido ya se vendió o se apartó.";
        }

        ViewBag.Customers = await Store.CustomerOptionsAsync();
        ViewBag.CustomerId = special?.CustomerId ?? customerId;

        return View(new PiecePickerModel
        {
            Controller = "Sale",
            OrderId = special?.SpecialOrderId,
            Pieces = await Store.PiecesAsync(ids)
        });
    }

    // Agrega una prenda por su codigo (tecleado o con lector)
    public async Task<IActionResult> Add(string? code, string? pieces, int? order)
    {
        var ids = ParseIds(pieces);
        var id = StoreRules.PieceId(code);
        var piece = id == null ? null : (await Store.PiecesAsync(new[] { id.Value })).FirstOrDefault();
        var special = await OrderAsync(order);
        var held = await Store.HeldPieceAsync(special);

        if (piece == null)
            TempData["ErrorMessage"] = "No existe ese código.";
        else if (piece.Status != PieceStatus.Available && piece.ProductPieceId != held)
            TempData["ErrorMessage"] = "Esa prenda ya está vendida, apartada o dada de baja.";
        else if (!StoreService.Offered(piece) && piece.Status == PieceStatus.Available)
            TempData["ErrorMessage"] = StoreService.Inactive;
        else if (StoreService.Price(piece) == null)
            TempData["ErrorMessage"] = "Esa prenda todavía no tiene precio.";
        else
            ids.Add(piece.ProductPieceId);

        return RedirectToAction(nameof(New), new { pieces = Ids(ids), order });
    }

    [HttpPost]
    public async Task<IActionResult> Create(string? pieces, int? order, CustomerChoice customer,
        decimal discount, decimal card, decimal transfer, decimal voucher, decimal? received, string? adminPassword,
        int[]? customerId = null)
    {
        var ids = ParseIds(pieces);
        var retry = new { pieces = Ids(ids), order };
        var items = await Store.PiecesAsync(ids);
        var special = await OrderAsync(order);
        var held = await Store.HeldPieceAsync(special);

        if (items.Count == 0 || items.Count != ids.Count)
            return Back("Agrega al menos una prenda.", nameof(New), retry);

        if (items.Any(p => StoreService.Price(p) == null
                || (p.Status != PieceStatus.Available && p.ProductPieceId != held)))
            return Back("Una de las prendas ya no está disponible. Quítala.", nameof(New), retry);

        // La prenda guardada para un pedido se entrega aunque despues se desactive
        if (items.Any(p => !StoreService.Offered(p) && p.ProductPieceId != held))
            return Back(StoreService.Inactive, nameof(New), retry);

        if (!ValidMoney(discount) || !ValidMoney(card) || !ValidMoney(transfer) || !ValidMoney(voucher))
            return Back("Revisa las cantidades de dinero.", nameof(New), retry);

        var subtotal = items.Sum(p => StoreService.Price(p)!.Value);
        var total = subtotal - discount;
        var cash = total - card - transfer - voucher;

        if (total < 0 || cash < 0)
            return Back("Lo capturado es más que el total.", nameof(New), retry);

        if (Short(received, cash))
            return Back($"Con lo que dio no alcanza: en efectivo son {StoreRules.Money(cash)}.", nameof(New), retry);

        var (buyer, problem) = await Store.ResolveAsync(customer);

        if (problem != null)
            return Back(problem, nameof(New), retry);

        // Se pueden juntar los vales de varios clientes (hijos, papas...); la venta queda a nombre de uno
        var lenders = customerId == null
            ? new List<Voucher>()
            : await Db.Vouchers.Where(v => customerId.Contains(v.CustomerId)).ToListAsync();
        var vouchers = lenders.Union(buyer?.Vouchers ?? new List<Voucher>()).ToList();

        if (voucher > 0 && (buyer == null || StoreRules.Balance(vouchers, StoreRules.Today) < voucher))
            return Back("A ese cliente no le alcanza el vale.", nameof(New), retry);

        string? authorizedBy = null;

        if (discount > 0)
        {
            var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

            if (!ok)
                return Back(NeedsPassword, nameof(New), retry);

            authorizedBy = admin;
        }

        var user = await Db.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);

        if (user == null)
            return Forbid();

        await using var transaction = await Db.Database.BeginTransactionAsync();

        var sale = new Sale { Customer = buyer, UserId = user.UserId, TotalAmount = total, CashReceived = Received(received, cash) };
        var pendingDiscount = discount;

        foreach (var piece in items)
        {
            var price = StoreService.Price(piece)!.Value;
            var off = Math.Min(pendingDiscount, price);
            pendingDiscount -= off;

            sale.SaleDetails.Add(new SaleDetail
            {
                ProductSizeStockId = piece.ProductSizeStockId,
                ProductPiece = piece,
                Quantity = 1,
                UnitPrice = price - off,
                Subtotal = price - off
            });
            StoreService.Take(piece, PieceStatus.Sold);
        }

        foreach (var (method, amount) in new[] { (PaymentMethod.Cash, cash), (PaymentMethod.Card, card), (PaymentMethod.Transfer, transfer) })
        {
            if (amount > 0)
                sale.SalePayments.Add(new SalePayment { PaymentMethod = method, Amount = amount });
        }

        Db.Sales.Add(sale);
        await Db.SaveChangesAsync();

        if (voucher > 0)
        {
            var spent = Store.SpendVouchers(vouchers, voucher, "Venta", sale.SaleId)!;

            foreach (var (used, part) in spent)
                sale.SalePayments.Add(new SalePayment { PaymentMethod = PaymentMethod.Voucher, Amount = part, Voucher = used });

            var others = spent.Where(s => s.Voucher.CustomerId != buyer!.CustomerId).Sum(s => s.Amount);

            if (others > 0)
                Store.Log(User, "Vale de otro cliente", $"Venta {sale.SaleId}: {StoreRules.Money(others)} de vales que no son de {StoreRules.Name(buyer!)}.");
        }

        if (special != null && items.Any(p => p.ProductPieceId == special.ProductPieceId))
            special.Status = SpecialOrderStatus.Completed;

        if (discount > 0)
            Store.Log(User, "Descuento", $"Venta {sale.SaleId}: descuento de {StoreRules.Money(discount)}.", authorizedBy);

        await Db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Done($"Venta guardada: {StoreRules.Money(total)}.{ChangeText(sale.CashReceived, cash)}", nameof(Details), new { id = sale.SaleId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var sale = await FindAsync(id);

        if (sale == null)
            return NotFound();

        return View(sale);
    }

    // Cambios y devoluciones: se entra con el codigo de la prenda que trae el cliente
    public async Task<IActionResult> Changes(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return View();

        var pieceId = StoreRules.PieceId(code);
        var detail = pieceId == null
            ? null
            : await Db.SaleDetails.Where(d => d.ProductPieceId == pieceId && d.ReturnedAt == null && !d.Defective)
                .OrderByDescending(d => d.SaleDetailId).FirstOrDefaultAsync();

        if (detail == null)
        {
            // Sin venta: puede ser una prenda en existencia a la que le vieron un defecto
            var stored = pieceId == null ? null : (await Store.PiecesAsync(new[] { pieceId.Value })).FirstOrDefault();

            if (stored?.Status == PieceStatus.Available)
                return View(stored);

            TempData["ErrorMessage"] = "No hay una venta ni una prenda en existencia con ese código.";
            return View();
        }

        return RedirectToAction(nameof(Exchange), new { id = detail.SaleId, detailId = detail.SaleDetailId });
    }

    // Cambio de prenda. Sin prendas nuevas, todo lo que pago queda en vale
    public async Task<IActionResult> Exchange(int id, int detailId, string? pieces, string? code)
    {
        var sale = await FindAsync(id);
        var detail = Returnable(sale, detailId);

        if (sale == null || detail == null)
            return NotFound();

        var ids = ParseIds(pieces);

        if (code != null)
        {
            var pieceId = StoreRules.PieceId(code);
            var piece = pieceId == null ? null : (await Store.PiecesAsync(new[] { pieceId.Value })).FirstOrDefault();

            if (piece == null)
                TempData["ErrorMessage"] = "No existe ese código.";
            else if (piece.Status != PieceStatus.Available || StoreService.Price(piece) == null || !StoreService.Offered(piece))
                TempData["ErrorMessage"] = "Esa prenda no está disponible.";
            else
                ids.Add(piece.ProductPieceId);

            return RedirectToAction(nameof(Exchange), new { id, detailId, pieces = Ids(ids) });
        }

        ViewBag.Customers = await Store.CustomerOptionsAsync();

        return View(new ExchangeModel { Sale = sale, Returned = detail, Pieces = await Store.PiecesAsync(ids), Late = IsLate(sale) });
    }

    [HttpPost, ActionName("Exchange")]
    public async Task<IActionResult> ExchangeConfirmed(int id, int detailId, string? pieces, CustomerChoice customer,
        decimal card, decimal transfer, decimal voucher, decimal? received, bool hasLabel, bool goodShape, string? adminPassword,
        bool defective = false, bool wait = false)
    {
        var sale = await FindAsync(id);
        var detail = Returnable(sale, detailId);

        if (sale == null || detail == null)
            return NotFound();

        var ids = ParseIds(pieces);
        var retry = new { id, detailId, pieces = Ids(ids) };

        if (!hasLabel || (!goodShape && !defective))
            return Back("Para el cambio debe traer la etiqueta y estar bien el cierre y los botones.", nameof(Exchange), retry);

        // Si el cliente espera al proveedor no se lleva otra ni se mueve dinero
        if (wait && (!defective || ids.Count > 0))
            return Back("Para esperar el cambio no agregues otra prenda.", nameof(Exchange), retry);

        var items = await Store.PiecesAsync(ids);

        if (items.Count != ids.Count || items.Any(p => p.Status != PieceStatus.Available || StoreService.Price(p) == null || !StoreService.Offered(p)))
            return Back("Una de las prendas ya no está disponible. Quítala.", nameof(Exchange), retry);

        var total = items.Sum(p => StoreService.Price(p)!.Value);
        var credit = detail.UnitPrice;
        var applied = Math.Min(credit, total);
        var leftover = credit - applied;

        if (!ValidMoney(card) || !ValidMoney(transfer) || !ValidMoney(voucher))
            return Back("Revisa las cantidades de dinero.", nameof(Exchange), retry);

        var cash = total - applied - card - transfer - voucher;

        if (cash < 0)
            return Back("Lo capturado es más que la diferencia.", nameof(Exchange), retry);

        if (Short(received, cash))
            return Back($"Con lo que dio no alcanza: en efectivo son {StoreRules.Money(cash)}.", nameof(Exchange), retry);

        // Despues de los 14 dias solo el administrador. Se revisa antes de tocar cualquier dato
        string? authorizedBy = null;

        if (IsLate(sale))
        {
            var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator);

            if (!ok)
                return Back(NeedsPassword, nameof(Exchange), retry);

            authorizedBy = admin;
        }

        // "Salio mala" da de baja la prenda: la encargada o el administrador lo autorizan
        if (defective && authorizedBy == null)
        {
            var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

            if (!ok)
                return Back(NeedsPassword, nameof(Exchange), retry);

            authorizedBy = admin;
        }

        var user = await Db.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);

        if (user == null)
            return Forbid();

        var buyer = sale.Customer;

        if (buyer != null)
        {
            await Db.Entry(buyer).Collection(c => c.Vouchers).LoadAsync();
        }
        else if (leftover > 0 || voucher > 0)
        {
            var (chosen, problem) = await Store.ResolveAsync(customer);

            if (chosen == null)
                return Back(problem ?? "Di a nombre de quién queda el vale.", nameof(Exchange), retry);

            buyer = sale.Customer = chosen;
        }

        if (voucher > 0 && StoreRules.Balance(buyer!.Vouchers, StoreRules.Today) < voucher)
            return Back("A ese cliente no le alcanza el vale.", nameof(Exchange), retry);

        if (wait)
        {
            detail.Defective = true;
            detail.ProductPiece!.Status = PieceStatus.Defective;
            Store.Log(User, "Prenda mala", $"Venta {id}: {LabelCode.Of(detail.ProductPiece.ProductPieceId)} espera el cambio del proveedor.", authorizedBy);
            await Db.SaveChangesAsync();

            return Done("Quedó apartada. El cliente espera el cambio.", nameof(Defective), null);
        }

        var returned = detail.ProductPiece!;
        var returnedName = $"{returned.ProductSizeStock.Product.Name} ({LabelCode.Of(returned.ProductPieceId)})";

        await using var transaction = await Db.Database.BeginTransactionAsync();

        detail.ReturnedAt = DateTime.UtcNow;
        detail.Defective = defective;

        // La que salio mala queda apartada hasta que el administrador diga que paso con ella
        if (defective)
            returned.Status = PieceStatus.Defective;
        else
            StoreService.Release(returned);

        Sale? replacement = null;

        if (items.Count > 0)
        {
            replacement = new Sale { Customer = buyer, UserId = user.UserId, TotalAmount = total, CashReceived = Received(received, cash) };

            foreach (var piece in items)
            {
                var price = StoreService.Price(piece)!.Value;
                replacement.SaleDetails.Add(new SaleDetail
                {
                    ProductSizeStockId = piece.ProductSizeStockId,
                    ProductPiece = piece,
                    Quantity = 1,
                    UnitPrice = price,
                    Subtotal = price
                });
                StoreService.Take(piece, PieceStatus.Sold);
            }

            foreach (var (method, amount) in new[] { (PaymentMethod.Exchange, applied), (PaymentMethod.Cash, cash), (PaymentMethod.Card, card), (PaymentMethod.Transfer, transfer) })
            {
                if (amount > 0)
                    replacement.SalePayments.Add(new SalePayment { PaymentMethod = method, Amount = amount });
            }

            Db.Sales.Add(replacement);
            await Db.SaveChangesAsync();

            if (voucher > 0)
            {
                foreach (var (used, part) in Store.SpendVoucher(buyer!, voucher, "Venta", replacement.SaleId)!)
                    replacement.SalePayments.Add(new SalePayment { PaymentMethod = PaymentMethod.Voucher, Amount = part, Voucher = used });
            }
        }

        if (leftover > 0)
            Store.AddVoucher(buyer!, leftover, VoucherSourceType.Return, $"Venta {id}");

        var result = replacement == null ? "sin prenda nueva" : $"por la venta {replacement.SaleId}";
        var toVoucher = leftover > 0 ? $" {StoreRules.Money(leftover)} a vale de {StoreRules.Name(buyer!)}." : "";
        var why = defective ? " Salió mala." : "";
        Store.Log(User, replacement == null ? "Devolución" : "Cambio", $"Venta {id}: regresó {returnedName}, {result}.{toVoucher}{why}", authorizedBy);
        await Db.SaveChangesAsync();
        await transaction.CommitAsync();

        var message = (replacement == null ? "Prenda devuelta." : $"Cambio hecho.{ChangeText(replacement.CashReceived, cash)}")
            + (leftover > 0 ? $" {StoreRules.Money(leftover)} quedaron en su vale." : "");

        return Done(message, nameof(Details), new { id = replacement?.SaleId ?? id });
    }

    // Se capturo y no se ha vendido, pero salio mala: se aparta sin dinero de por medio
    [HttpPost]
    public async Task<IActionResult> SetAside(int id, string? adminPassword)
    {
        var piece = (await Store.PiecesAsync(new[] { id })).FirstOrDefault();

        if (piece is not { Status: PieceStatus.Available })
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Changes), new { code = id });

        StoreService.Take(piece, PieceStatus.Defective);
        Store.Log(User, "Prenda mala", $"{LabelCode.Of(id)} apartada sin haberse vendido.", admin);
        await Db.SaveChangesAsync();

        return Done($"{LabelCode.Of(id)} quedó apartada.", nameof(Defective), null);
    }

    // Prendas malas apartadas, en espera de ver si el proveedor las cambia
    public async Task<IActionResult> Defective()
    {
        var pieces = await Db.ProductPieces
            .Include(p => p.ProductSizeStock).ThenInclude(s => s.Product)
            .Where(p => p.Status == PieceStatus.Defective)
            .OrderBy(p => p.ProductPieceId)
            .ToListAsync();
        var ids = pieces.Select(p => (int?)p.ProductPieceId).ToList();
        var sales = await Db.SaleDetails
            .Include(d => d.Sale).ThenInclude(s => s.Customer)
            .Where(d => d.Defective && ids.Contains(d.ProductPieceId))
            .ToListAsync();

        return View(pieces.Select(p => new DefectiveRow(p, sales.FirstOrDefault(d => d.ProductPieceId == p.ProductPieceId))).ToList());
    }

    // id es la prenda. changed: el proveedor si la cambio. Si no, se da de baja y su costo es perdida
    [HttpPost, Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Resolve(int id, bool changed)
    {
        var piece = await Db.ProductPieces.Include(p => p.ProductSizeStock)
            .FirstOrDefaultAsync(p => p.ProductPieceId == id && p.Status == PieceStatus.Defective);

        if (piece == null)
            return NotFound();

        // La venta de la que regreso, si es que se habia vendido
        var detail = await Db.SaleDetails
            .Include(d => d.Sale).ThenInclude(s => s.Customer!).ThenInclude(c => c.Vouchers)
            .FirstOrDefaultAsync(d => d.ProductPieceId == id && d.Defective);
        var waiting = detail is { ReturnedAt: null };
        var code = LabelCode.Of(id);
        string message;

        if (changed)
        {
            if (detail != null)
                detail.Defective = false;

            // El cliente que esperaba se lleva la nueva; si no, vuelve a exhibicion
            if (waiting)
            {
                piece.Status = PieceStatus.Sold;
                message = $"{code} entregada al cliente.";
            }
            else
            {
                piece.Status = PieceStatus.Available;
                piece.ProductSizeStock.Quantity++;
                message = $"{code} regresó a exhibición.";
            }
        }
        else
        {
            piece.Status = PieceStatus.Removed;
            piece.WrittenOffAt = DateTime.UtcNow;
            message = $"{code} dada de baja.";

            if (waiting)
            {
                detail!.ReturnedAt = DateTime.UtcNow;
                Store.AddVoucher(detail.Sale.Customer!, detail.UnitPrice, VoucherSourceType.Return, $"Venta {detail.SaleId}");
                message += $" {StoreRules.Money(detail.UnitPrice)} quedaron en su vale.";
            }
        }

        Store.Log(User, "Prenda mala", message);
        await Db.SaveChangesAsync();

        return Done(message, nameof(Defective), null);
    }

    private static SaleDetail? Returnable(Sale? sale, int detailId) =>
        sale?.SaleDetails.FirstOrDefault(d => d.SaleDetailId == detailId && d.ReturnedAt == null && !d.Defective && d.ProductPiece != null);

    private static bool IsLate(Sale sale) =>
        StoreRules.Today > StoreRules.ExchangeUntil(StoreRules.ToStoreDate(sale.CreatedAt));

    // "Con cuanto paga" es opcional; si se escribe debe alcanzar
    private static bool Short(decimal? received, decimal cash) =>
        received is > 0 && (received < cash || received > MaxMoney);

    private static decimal? Received(decimal? received, decimal cash) =>
        cash > 0 && received is > 0 ? received : null;

    private static string ChangeText(decimal? received, decimal cash) =>
        received == null ? (cash > 0 ? $" En efectivo {StoreRules.Money(cash)}." : "")
            : $" Cambio a entregar: {StoreRules.Money(received.Value - cash)}.";

    private Task<Sale?> FindAsync(int id) =>
        Db.Sales
            .Include(s => s.Customer)
            .Include(s => s.User)
            .Include(s => s.SalePayments)
            .Include(s => s.SaleDetails).ThenInclude(d => d.ProductPiece!).ThenInclude(p => p.ProductSizeStock).ThenInclude(s => s.Product)
            .FirstOrDefaultAsync(s => s.SaleId == id);

    private async Task<SpecialOrder?> OrderAsync(int? id) =>
        id == null ? null : await Db.SpecialOrders.FirstOrDefaultAsync(o => o.SpecialOrderId == id
            && (o.Status == SpecialOrderStatus.Found || o.Status == SpecialOrderStatus.WaitingForCustomer));
}
