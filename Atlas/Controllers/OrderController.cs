using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

// Pedidos de clientes (SpecialOrder) y la lista para ir a surtir
public class OrderController : StoreController
{
    public OrderController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index() =>
        View(await Query().OrderBy(o => o.Status).ThenBy(o => o.NeededBy).Take(200).ToListAsync());

    public async Task<IActionResult> Supply()
    {
        ViewBag.Low = await Store.LowStockAsync();

        var orders = await Query()
            .Include(o => o.ProductType!.Department)
            .Where(o => o.Status == SpecialOrderStatus.Pending || o.Status == SpecialOrderStatus.Searching)
            .ToListAsync();
        var paid = await Store.PaidOrdersAsync(orders.Select(o => o.SpecialOrderId).ToList());
        ViewBag.Paid = paid;

        // Por prenda, para ir local por local; bebe va aparte al final.
        // En cada prenda primero quien ya dejo dinero
        return View(orders
            .OrderBy(o => o.ProductType?.Department?.Name == "Bebé")
            .ThenBy(o => o.ProductType == null)
            .ThenBy(o => o.ProductType?.Name, StringComparer.Create(new System.Globalization.CultureInfo("es-MX"), false))
            .ThenBy(o => !paid.Contains(o.SpecialOrderId))
            .ThenBy(o => o.NeededBy)
            .ToList());
    }

    public async Task<IActionResult> New(int? customerId)
    {
        ViewBag.Customers = await Store.CustomerOptionsAsync();
        ViewBag.CustomerId = customerId;
        ViewBag.Types = await Db.ProductTypes.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
        var typeSizes = await Db.ProductTypeSizes
            .Where(t => t.Size.IsActive)
            .OrderBy(t => t.Size.DisplayOrder)
            .Select(t => new { t.ProductTypeId, t.Size.Name })
            .ToListAsync();
        ViewBag.TypeSizes = typeSizes.ToLookup(t => t.ProductTypeId, t => t.Name);
        ViewBag.Sizes = await Db.Sizes.Where(s => s.IsActive).OrderBy(s => s.DisplayOrder).Select(s => s.Name).ToListAsync();
        ViewBag.Departments = await Db.Departments.Where(d => d.IsActive).OrderBy(d => d.Name == "Accesorios").ThenBy(d => d.DepartmentId).ToListAsync();

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CustomerChoice customer, int productTypeId, List<string> sizes,
        List<string> colors, string? notes, DateOnly? neededBy, decimal deposit,
        PaymentMethod depositMethod = PaymentMethod.Cash)
    {
        var parts = new List<string>();

        if (sizes.Count > 0)
            parts.Add("Talla " + string.Join(", ", sizes));

        if (colors.Count > 0)
            parts.Add("Color " + string.Join(", ", colors));

        if (TextRules.Sentence(notes) is string note)
            parts.Add(note);

        var requestedItem = string.Join(". ", parts);

        if (requestedItem.Length is 0 or > 300)
            return Back("Elige talla o color, o escribe cómo es la prenda.", nameof(New));

        if (!ValidMoney(deposit) || depositMethod is not (PaymentMethod.Cash or PaymentMethod.Card or PaymentMethod.Transfer))
            return Back("Revisa las cantidades de dinero.", nameof(New));

        if (deposit > 0 && await Store.MoneyProblemAsync(User, depositMethod) is { } refused)
            return Back(refused, nameof(New));

        var (buyer, problem) = await Store.ResolveAsync(customer);

        if (buyer == null)
            return Back(problem ?? "Elige quién lo pidió.", nameof(New));

        var type = await Db.ProductTypes.FindAsync(productTypeId);
        var order = new SpecialOrder
        {
            Customer = buyer,
            OrderType = SpecialOrderType.CustomerRequest,
            ProductType = type,
            RequestedItem = requestedItem,
            NeededBy = neededBy ?? StoreRules.NextSaturday(StoreRules.Today),
            Status = SpecialOrderStatus.Pending
        };

        await using var transaction = await Db.Database.BeginTransactionAsync();

        Db.SpecialOrders.Add(order);
        await Db.SaveChangesAsync();

        if (deposit > 0)
        {
            var voucher = Store.AddVoucher(buyer, deposit, VoucherSourceType.OrderDeposit, StoreService.OrderReference(order.SpecialOrderId));
            voucher.DepositMethod = depositMethod;
            Store.Log(User, depositMethod == PaymentMethod.Cash ? "Anticipo" : "Anticipo por confirmar",
                $"Pedido {order.SpecialOrderId}: {StoreRules.Money(deposit)} ({StoreRules.Name(depositMethod).ToLowerInvariant()}).");
            await Db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        return Done("Pedido anotado.", nameof(Details), new { id = order.SpecialOrderId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await FindAsync(id);

        if (order == null)
            return NotFound();

        ViewBag.Deposit = await Store.OrderDepositAsync(id);

        return View(order);
    }

    // "Fui y no estaba". Al tercer intento se cancela; el dinero sigue en su vale
    [HttpPost]
    public async Task<IActionResult> Missed(int id, bool fromSupply = false)
    {
        var order = await FindAsync(id);

        if (order is not { Status: SpecialOrderStatus.Pending or SpecialOrderStatus.Searching })
            return NotFound();

        order.Attempts++;
        var last = order.Attempts >= StoreRules.MaxAttempts;
        order.Status = last ? SpecialOrderStatus.Cancelled : SpecialOrderStatus.Searching;

        if (last)
            Store.Log(User, "Pedido cancelado", $"Pedido {id}: no se encontró en {StoreRules.MaxAttempts} intentos.");

        await Db.SaveChangesAsync();
        var message = last
            ? "Ya fueron 3 intentos: el pedido se canceló. Si dejó dinero, sigue en su vale."
            : $"Anotado. Van {order.Attempts} de {StoreRules.MaxAttempts} intentos.";

        return fromSupply ? Done(message, nameof(Supply)) : Done(message, nameof(Details), new { id });
    }

    // Llego la prenda (ya capturada y con etiqueta). Solo se guarda si el cliente dejo dinero
    [HttpPost]
    public async Task<IActionResult> Arrived(int id, string? code)
    {
        var order = await FindAsync(id);

        if (order is not { Status: SpecialOrderStatus.Pending or SpecialOrderStatus.Searching })
            return NotFound();

        var pieceId = StoreRules.PieceId(code);
        var piece = pieceId == null ? null : (await Store.PiecesAsync(new[] { pieceId.Value })).FirstOrDefault();

        if (piece is not { Status: PieceStatus.Available } || !StoreService.Offered(piece))
            return Back("Ese código no existe o la prenda no está disponible.", nameof(Details), new { id });

        var keep = await Store.OrderDepositAsync(id) > 0;
        order.ProductPiece = piece;
        order.Status = SpecialOrderStatus.Found;

        if (keep)
            StoreService.Take(piece, PieceStatus.Reserved);

        await Db.SaveChangesAsync();

        return Done(keep ? "Ligada al pedido y guardada para el cliente." : "Ligada al pedido. Como no dejó dinero, se queda en exhibición.",
            nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Notified(int id)
    {
        var order = await FindAsync(id);

        if (order is not { Status: SpecialOrderStatus.Found })
            return NotFound();

        order.Status = SpecialOrderStatus.WaitingForCustomer;
        await Db.SaveChangesAsync();

        return Done("Marcado como avisado.", nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? adminPassword)
    {
        var order = await FindAsync(id);

        if (order == null || order.Status is SpecialOrderStatus.Completed or SpecialOrderStatus.Cancelled)
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Details), new { id });

        if (await Store.HeldPieceAsync(order) != null)
            StoreService.Release(order.ProductPiece!);

        order.Status = SpecialOrderStatus.Cancelled;
        Store.Log(User, "Pedido cancelado", $"Pedido {id}: {order.RequestedItem}", admin);
        await Db.SaveChangesAsync();

        return Done("Pedido cancelado. Si dejó dinero, sigue en su vale.", nameof(Details), new { id });
    }

    private IQueryable<SpecialOrder> Query() =>
        Db.SpecialOrders
            .Include(o => o.Customer)
            .Include(o => o.ProductType)
            .Include(o => o.ProductPiece!).ThenInclude(p => p.ProductSizeStock).ThenInclude(s => s.Product);

    private Task<SpecialOrder?> FindAsync(int id) => Query().FirstOrDefaultAsync(o => o.SpecialOrderId == id);
}
