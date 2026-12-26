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

        if (special?.ProductPieceId != null && !ids.Contains(special.ProductPieceId.Value))
            ids.Add(special.ProductPieceId.Value);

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

        if (piece == null)
            TempData["ErrorMessage"] = "No existe ese código.";
        else if (piece.Status != PieceStatus.Available && piece.ProductPieceId != special?.ProductPieceId)
            TempData["ErrorMessage"] = "Esa prenda ya está vendida, apartada o dada de baja.";
        else if (StoreService.Price(piece) == null)
            TempData["ErrorMessage"] = "Esa prenda todavía no tiene precio.";
        else
            ids.Add(piece.ProductPieceId);

        return RedirectToAction(nameof(New), new { pieces = Ids(ids), order });
    }

    [HttpPost]
    public async Task<IActionResult> Create(string? pieces, int? order, CustomerChoice customer,
        decimal discount, decimal card, decimal transfer, decimal voucher, string? adminPassword)
    {
        var ids = ParseIds(pieces);
        var retry = new { pieces = Ids(ids), order };
        var items = await Store.PiecesAsync(ids);
        var special = await OrderAsync(order);

        if (items.Count == 0 || items.Count != ids.Count)
            return Back("Agrega al menos una prenda.", nameof(New), retry);

        if (items.Any(p => StoreService.Price(p) == null
                || (p.Status != PieceStatus.Available && p.ProductPieceId != special?.ProductPieceId)))
            return Back("Una de las prendas ya no está disponible. Quítala.", nameof(New), retry);

        if (!ValidMoney(discount) || !ValidMoney(card) || !ValidMoney(transfer) || !ValidMoney(voucher))
            return Back("Revisa las cantidades de dinero.", nameof(New), retry);

        var subtotal = items.Sum(p => StoreService.Price(p)!.Value);
        var total = subtotal - discount;
        var cash = total - card - transfer - voucher;

        if (total < 0 || cash < 0)
            return Back("Lo capturado es más que el total.", nameof(New), retry);

        var (buyer, problem) = await Store.ResolveAsync(customer);

        if (problem != null)
            return Back(problem, nameof(New), retry);

        if (voucher > 0 && (buyer == null || StoreRules.Balance(buyer.Vouchers, StoreRules.Today) < voucher))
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

        var sale = new Sale { Customer = buyer, UserId = user.UserId, TotalAmount = total };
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
            foreach (var (used, part) in Store.SpendVoucher(buyer!, voucher, "Venta", sale.SaleId)!)
                sale.SalePayments.Add(new SalePayment { PaymentMethod = PaymentMethod.Voucher, Amount = part, Voucher = used });
        }

        if (special != null && items.Any(p => p.ProductPieceId == special.ProductPieceId))
            special.Status = SpecialOrderStatus.Completed;

        if (discount > 0)
            Store.Log(User, "Descuento", $"Venta {sale.SaleId}: descuento de {StoreRules.Money(discount)}.", authorizedBy);

        await Db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Done($"Venta guardada: {StoreRules.Money(total)}. En efectivo {StoreRules.Money(cash)}.", nameof(Details), new { id = sale.SaleId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var sale = await FindAsync(id);

        if (sale == null)
            return NotFound();

        ViewBag.Customers = await Store.CustomerOptionsAsync();

        return View(sale);
    }

    // Devolucion: la prenda regresa y el dinero queda en vale
    [HttpPost]
    public async Task<IActionResult> Return(int id, int detailId, CustomerChoice customer, string? adminPassword)
    {
        var sale = await FindAsync(id);
        var detail = sale?.SaleDetails.FirstOrDefault(d => d.SaleDetailId == detailId && d.ReturnedAt == null);

        if (sale == null || detail?.ProductPiece == null)
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Details), new { id });

        var buyer = sale.Customer;

        if (buyer == null)
        {
            var (chosen, problem) = await Store.ResolveAsync(customer);

            if (chosen == null)
                return Back(problem ?? "Di a nombre de quién queda el vale.", nameof(Details), new { id });

            buyer = sale.Customer = chosen;
        }
        else
        {
            await Db.Entry(buyer).Collection(c => c.Vouchers).LoadAsync();
        }

        detail.ReturnedAt = DateTime.UtcNow;
        StoreService.Release(detail.ProductPiece);

        if (detail.UnitPrice > 0)
            Store.AddVoucher(buyer, detail.UnitPrice, VoucherSourceType.Return, $"Venta {id}");

        Store.Log(User, "Devolución", $"Venta {id}: {detail.ProductPiece.ProductSizeStock.Product.Name}, {StoreRules.Money(detail.UnitPrice)} a vale de {StoreRules.Name(buyer)}.", admin);
        await Db.SaveChangesAsync();

        return Done("Prenda devuelta. El dinero quedó en vale.", nameof(Details), new { id });
    }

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
