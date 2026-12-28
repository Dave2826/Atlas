using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class LayawayController : StoreController
{
    public LayawayController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index() =>
        View(await Query().OrderBy(l => l.Status).ThenBy(l => l.ExpirationDate).Take(200).ToListAsync());

    public async Task<IActionResult> New(string? pieces, int? customerId)
    {
        ViewBag.Customers = await Store.CustomerOptionsAsync();
        ViewBag.CustomerId = customerId;

        return View(new PiecePickerModel { Controller = "Layaway", Pieces = await Store.PiecesAsync(ParseIds(pieces)) });
    }

    public async Task<IActionResult> Add(string? code, string? pieces)
    {
        var ids = ParseIds(pieces);
        var id = StoreRules.PieceId(code);
        var piece = id == null ? null : (await Store.PiecesAsync(new[] { id.Value })).FirstOrDefault();

        if (piece == null)
            TempData["ErrorMessage"] = "No existe ese código.";
        else if (piece.Status != PieceStatus.Available)
            TempData["ErrorMessage"] = "Esa prenda ya está vendida, apartada o dada de baja.";
        else if (!StoreService.Offered(piece) && piece.Status == PieceStatus.Available)
            TempData["ErrorMessage"] = StoreService.Inactive;
        else if (StoreService.Price(piece) == null)
            TempData["ErrorMessage"] = "Esa prenda todavía no tiene precio.";
        else
            ids.Add(piece.ProductPieceId);

        return RedirectToAction(nameof(New), new { pieces = Ids(ids) });
    }

    // El anticipo es recomendado pero no obligatorio (clientes de confianza)
    [HttpPost]
    public async Task<IActionResult> Create(string? pieces, CustomerChoice customer, decimal deposit, PaymentMethod method, string? notes)
    {
        var ids = ParseIds(pieces);
        var retry = new { pieces = Ids(ids) };
        var items = await Store.PiecesAsync(ids);

        if (!CanPayWith(method))
            method = PaymentMethod.Cash;

        if (items.Count == 0 || items.Count != ids.Count)
            return Back("Agrega al menos una prenda.", nameof(New), retry);

        if (items.Any(p => p.Status != PieceStatus.Available || StoreService.Price(p) == null))
            return Back("Una de las prendas ya no está disponible. Quítala.", nameof(New), retry);

        if (!items.All(StoreService.Offered))
            return Back(StoreService.Inactive, nameof(New), retry);

        var total = items.Sum(p => StoreService.Price(p)!.Value);

        if (!ValidMoney(deposit) || deposit > total || !CanPayWith(method))
            return Back("El anticipo no puede ser mayor que el total.", nameof(New), retry);

        var (buyer, problem) = await Store.ResolveAsync(customer);

        if (buyer == null)
            return Back(problem ?? "Elige el cliente del apartado.", nameof(New), retry);

        if (deposit > 0 && method == PaymentMethod.Voucher && StoreRules.Balance(buyer.Vouchers, StoreRules.Today) < deposit)
            return Back("A ese cliente no le alcanza el vale.", nameof(New), retry);

        await using var transaction = await Db.Database.BeginTransactionAsync();

        var lastSlip = await Db.Layaways.OrderByDescending(l => l.LayawayId).Select(l => l.SlipNumber).FirstOrDefaultAsync();

        var layaway = new Layaway
        {
            SlipNumber = StoreRules.NextSlip(lastSlip),
            Customer = buyer,
            ExpirationDate = StoreRules.FromDate(StoreRules.LayawayExpiry(StoreRules.Today)),
            Status = LayawayStatus.Active,
            Notes = TextRules.Sentence(notes)
        };

        foreach (var piece in items)
        {
            layaway.LayawayItems.Add(new LayawayItem
            {
                ProductSizeStockId = piece.ProductSizeStockId,
                ProductPiece = piece,
                Quantity = 1,
                OriginalPrice = StoreService.Price(piece)!.Value,
                Status = LayawayItemStatus.Pending
            });
            StoreService.Take(piece, PieceStatus.Reserved);
        }

        Db.Layaways.Add(layaway);
        await Db.SaveChangesAsync();

        if (deposit > 0)
        {
            AddPayment(layaway, deposit, method);
            await Db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        TempData["Hojita"] = true;

        return Done($"Apartado guardado con la hojita {layaway.SlipNumber}. Vence el {StoreRules.Date(layaway.ExpirationDate)}.", nameof(Details), new { id = layaway.LayawayId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var layaway = await FindAsync(id);

        return layaway == null ? NotFound() : View(layaway);
    }

    [HttpPost]
    public async Task<IActionResult> Pay(int id, decimal amount, PaymentMethod method)
    {
        var layaway = await FindAsync(id);

        if (layaway is not { Status: LayawayStatus.Active })
            return NotFound();

        var owed = layaway.LayawayItems.Sum(i => i.OriginalPrice) - layaway.LayawayPayments.Sum(p => p.Amount);

        if (!ValidMoney(amount) || amount <= 0 || amount > owed || !CanPayWith(method))
            return Back($"El abono debe ser de {StoreRules.Money(owed)} o menos.", nameof(Details), new { id });

        if (method == PaymentMethod.Voucher && StoreRules.Balance(layaway.Customer.Vouchers, StoreRules.Today) < amount)
            return Back("A ese cliente no le alcanza el vale.", nameof(Details), new { id });

        AddPayment(layaway, amount, method);
        await Db.SaveChangesAsync();

        return Done($"Abono guardado. Resta {StoreRules.Money(owed - amount)}.", nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Deliver(int id)
    {
        var layaway = await FindAsync(id);

        if (layaway is not { Status: LayawayStatus.Active })
            return NotFound();

        if (layaway.LayawayPayments.Sum(p => p.Amount) < layaway.LayawayItems.Sum(i => i.OriginalPrice))
            return Back("Todavía falta dinero por pagar.", nameof(Details), new { id });

        var user = await Db.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);

        if (user == null)
            return Forbid();

        // Al entregar queda como venta del dia: sale en el reporte y se puede cambiar.
        // Sin pagos: el dinero ya se conto en cada abono
        var sale = new Sale { Customer = layaway.Customer, UserId = user.UserId, TotalAmount = layaway.LayawayItems.Sum(i => i.OriginalPrice) };

        foreach (var item in layaway.LayawayItems)
        {
            item.Status = LayawayItemStatus.Delivered;
            item.PaidAmount = item.OriginalPrice;
            StoreService.Take(item.ProductPiece!, PieceStatus.Sold);
            sale.SaleDetails.Add(new SaleDetail
            {
                ProductSizeStockId = item.ProductSizeStockId,
                ProductPiece = item.ProductPiece,
                Quantity = 1,
                UnitPrice = item.OriginalPrice,
                Subtotal = item.OriginalPrice
            });
        }

        Db.Sales.Add(sale);

        layaway.Status = LayawayStatus.Completed;
        await Db.SaveChangesAsync();

        return Done("Apartado liquidado y entregado.", nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Extend(int id, int days, string? adminPassword)
    {
        var layaway = await FindAsync(id);

        if (layaway is not { Status: LayawayStatus.Active } || days is < 1 or > 90)
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Details), new { id });

        var current = StoreRules.ToStoreDate(layaway.ExpirationDate);
        var from = current > StoreRules.Today ? current : StoreRules.Today;
        layaway.ExpirationDate = StoreRules.FromDate(from.AddDays(days));
        Store.Log(User, "Prórroga de apartado", $"Apartado {id} de {StoreRules.Name(layaway.Customer)}: {days} días más.", admin);
        await Db.SaveChangesAsync();

        return Done($"Nueva fecha: {StoreRules.Date(layaway.ExpirationDate)}.", nameof(Details), new { id });
    }

    // Cancelar o vencer: la prenda regresa y lo abonado queda en vale
    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? adminPassword)
    {
        var layaway = await FindAsync(id);

        if (layaway is not { Status: LayawayStatus.Active })
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Details), new { id });

        foreach (var item in layaway.LayawayItems)
        {
            item.Status = LayawayItemStatus.Cancelled;
            StoreService.Release(item.ProductPiece!);
        }

        var paid = layaway.LayawayPayments.Sum(p => p.Amount);

        if (paid > 0)
            Store.AddVoucher(layaway.Customer, paid, VoucherSourceType.LayawayCancellation, $"Apartado {id}");

        layaway.Status = LayawayStatus.Cancelled;
        Store.Log(User, "Apartado cancelado", $"Apartado {id} de {StoreRules.Name(layaway.Customer)}: {StoreRules.Money(paid)} a vale.", admin);
        await Db.SaveChangesAsync();

        return Done(paid > 0 ? $"Cancelado. {StoreRules.Money(paid)} quedaron en su vale." : "Cancelado. La prenda regresó a la venta.", nameof(Details), new { id });
    }

    // Solo formas de pago con dinero o vale; "prenda que regreso" es solo de los cambios
    private static bool CanPayWith(PaymentMethod method) =>
        method is PaymentMethod.Cash or PaymentMethod.Card or PaymentMethod.Transfer or PaymentMethod.Voucher;

    private void AddPayment(Layaway layaway, decimal amount, PaymentMethod method)
    {
        if (method == PaymentMethod.Voucher)
            Store.SpendVoucher(layaway.Customer, amount, "Apartado", layaway.LayawayId);

        layaway.LayawayPayments.Add(new LayawayPayment { Amount = amount, PaymentMethod = method });
    }

    private IQueryable<Layaway> Query() =>
        Db.Layaways
            .Include(l => l.Customer)
            .Include(l => l.LayawayPayments)
            .Include(l => l.LayawayItems).ThenInclude(i => i.ProductPiece!).ThenInclude(p => p.ProductSizeStock).ThenInclude(s => s.Product);

    private Task<Layaway?> FindAsync(int id) =>
        Query().Include(l => l.Customer.Vouchers).FirstOrDefaultAsync(l => l.LayawayId == id);
}
