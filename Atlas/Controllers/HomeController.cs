using Atlas.Data;
using Atlas.Models;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Atlas.Controllers;

[Authorize]
public class HomeController : Controller
{
    private const int MaxPending = 6;

    private readonly AtlasDbContext _context;

    private readonly StoreService _store;

    public HomeController(AtlasDbContext context, StoreService store)
    {
        _context = context;
        _store = store;
    }

    // Solo lectura: cifras y productos que conviene revisar
    public async Task<IActionResult> Index()
    {
        var products = await _context.Products
            .Where(p => p.IsActive)
            .Select(p => new HomeProduct(
                p.ProductId,
                p.Name,
                p.SalePrice,
                p.ProductSizeStocks.Sum(s => s.Quantity)))
            .ToListAsync();

        var pending = new List<HomePending>();

        if (User.IsInRole(Roles.Administrator))
            pending.AddRange(products.Where(p => p.SalePrice == null)
                .Select(p => new HomePending(p.ProductId, p.Name, "Falta el precio", PendingKind.Price)));

        var low = await _store.LowStockAsync();

        // Los que nunca han tenido piezas; los demas salen en "Para el proximo surtido"
        pending.AddRange(products.Where(p => p.Pieces == 0 && low.All(l => l.ProductId != p.ProductId))
            .Select(p => new HomePending(p.ProductId, p.Name, "Sin existencias", PendingKind.Empty)));

        var today = StoreRules.Today;
        var layaways = await _context.Layaways.Include(l => l.Customer)
            .Where(l => l.Status == LayawayStatus.Active)
            .OrderBy(l => l.ExpirationDate).ToListAsync();
        var vouchers = await _context.Vouchers.Include(v => v.Customer)
            .Where(v => v.RemainingAmount > 0 && v.Status != VoucherStatus.Cancelled).ToListAsync();
        var orders = await _context.SpecialOrders.Include(o => o.Customer)
            .Where(o => o.Status == SpecialOrderStatus.Pending || o.Status == SpecialOrderStatus.Searching
                || o.Status == SpecialOrderStatus.Found)
            .OrderBy(o => o.NeededBy).ToListAsync();

        var customers = new List<HomeNotice>();

        customers.AddRange(orders.Select(o => new HomeNotice("Order", "Details", o.SpecialOrderId,
            o.Customer == null ? "Pedido" : StoreRules.Name(o.Customer),
            o.Status == SpecialOrderStatus.Found ? "Su pedido ya llegó, falta avisarle" : "Pedido por conseguir: " + o.RequestedItem)));
        customers.AddRange(layaways.Where(l => StoreRules.ToStoreDate(l.ExpirationDate) <= today.AddDays(3))
            .Select(l => new HomeNotice("Layaway", "Details", l.LayawayId, StoreRules.Name(l.Customer),
                StoreRules.ToStoreDate(l.ExpirationDate) < today ? "Apartado vencido" : "Apartado por vencer")));
        customers.AddRange(vouchers
            .Where(v => StoreRules.IsUsable(v, today) && StoreRules.ToStoreDate(v.ExpirationDate) <= today.AddDays(7))
            .GroupBy(v => v.CustomerId)
            .Select(g => new HomeNotice("Voucher", "Customer", g.Key, StoreRules.Name(g.First().Customer),
                "Vale por vencer: " + StoreRules.Money(g.Sum(v => v.RemainingAmount)))));

        RentModel? rent = null;
        Atlas.Models.Entities.CashSession? cashAlert = null;

        if (User.IsInRole(Roles.Administrator))
        {
            var (goal, saved, _) = await _store.RentAsync(new DateOnly(today.Year, today.Month, 1));
            rent = new RentModel { Today = today, Goal = goal, Saved = saved };
        }

        if (User.IsInRole(Roles.Administrator))
        {
            var last = await _context.CashSessions.Include(c => c.User).Include(c => c.Expenses)
                .Where(c => c.Day < today).OrderByDescending(c => c.Day).FirstOrDefaultAsync();

            if (last != null)
                await _store.MarkAfterCloseAsync(new[] { last });

            if (last != null && (last.AfterClose != 0 || last.ClosedAt == null || last.ClosingAmount != last.ExpectedAmount
                || last.LeftForChange < StoreRules.CashFund || last.OpeningAmount < StoreRules.CashFund))
                cashAlert = last;
        }

        var review = new List<Atlas.Models.Entities.AuditEntry>();
        var reviewTotal = 0;

        if (User.IsInRole(Roles.Administrator))
        {
            var since = DateTime.UtcNow.AddDays(-7);
            var odd = _context.AuditEntries.Where(a => a.CreatedAt >= since && StoreRules.OddActions.Contains(a.Action));
            reviewTotal = await odd.CountAsync();
            review = await odd.OrderByDescending(a => a.CreatedAt).Take(MaxPending).ToListAsync();
        }

        var shift = await _store.OpenShiftAsync(User.Identity!.Name!);

        return View(new HomeViewModel
        {
            Review = review,
            ReviewTotal = reviewTotal,
            UnclosedDay = await _context.CashSessions.Where(c => c.Day < today && c.ClosedAt == null)
                .OrderBy(c => c.Day).Select(c => (DateOnly?)c.Day).FirstOrDefaultAsync(),
            ShiftStart = shift?.Start,
            Cash = await _store.CashAsync(today),
            CashAlert = cashAlert,
            Rent = rent,
            Customers = customers.Take(MaxPending).ToList(),
            CustomersTotal = customers.Count,
            ProductCount = products.Count,
            PieceCount = products.Sum(p => p.Pieces),
            Low = low.Take(MaxPending).ToList(),
            LowTotal = low.Count,
            Pending = pending.Take(MaxPending).ToList(),
            PendingTotal = pending.Count
        });
    }

    // Guia para saber a que equivale cada talla
    public IActionResult Sizes()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult Missing()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private record HomeProduct(int ProductId, string Name, decimal? SalePrice, int Pieces);
}
