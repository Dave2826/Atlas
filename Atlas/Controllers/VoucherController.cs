using Atlas.Data;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class VoucherController : StoreController
{
    public VoucherController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    // Un renglon por cliente con dinero a favor, vigente o vencido
    public async Task<IActionResult> Index() =>
        View(await Db.Customers.Include(c => c.Vouchers)
            .Where(c => c.Vouchers.Any(v => v.RemainingAmount > 0 && v.Status != VoucherStatus.Cancelled))
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .ToListAsync());

    public async Task<IActionResult> Customer(int id)
    {
        var customer = await Db.Customers
            .Include(c => c.Vouchers).ThenInclude(v => v.VoucherTransactions)
            .FirstOrDefaultAsync(c => c.CustomerId == id);

        return customer == null ? NotFound() : View(customer);
    }

    // Vale capturado a mano (por ejemplo, los que estan en la libreta)
    public async Task<IActionResult> New(int? customerId)
    {
        ViewBag.Customers = await Store.CustomerOptionsAsync();
        ViewBag.CustomerId = customerId;

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CustomerChoice customer, decimal amount,
        PaymentMethod method = PaymentMethod.Cash, bool fromBook = false)
    {
        if (!ValidMoney(amount) || amount <= 0)
            return Back("Escribe cuánto dejó.", nameof(New));

        // Un vale es dinero: o entra a la caja, o lo copia el administrador de la libreta
        if (fromBook && !User.IsInRole(Roles.Administrator))
            return Back("Los vales de la libreta solo los captura el administrador.", nameof(New));

        if (!fromBook)
        {
            if (method is not (PaymentMethod.Cash or PaymentMethod.Card or PaymentMethod.Transfer))
                return Back("Elige cómo lo dejó.", nameof(New));

            if (method != PaymentMethod.Cash && !User.CanEditCatalogs())
                return Back("Con tarjeta o transferencia lo registra la encargada, que revisa que sí haya llegado.", nameof(New));

            if (method == PaymentMethod.Cash && await Store.CashAsync(StoreRules.Today) is not { ClosedAt: null })
                return Back("Para recibir efectivo la caja debe estar abierta.", nameof(New));
        }

        var (buyer, problem) = await Store.ResolveAsync(customer);

        if (buyer == null)
            return Back(problem ?? "Elige el cliente.", nameof(New));

        var voucher = Store.AddVoucher(buyer, amount, VoucherSourceType.Manual, null);
        voucher.DepositMethod = fromBook ? null : method;
        var how = fromBook ? "copiado de la libreta" : StoreRules.Name(method).ToLowerInvariant();
        Store.Log(User, "Vale nuevo", $"{StoreRules.Money(amount)} a nombre de {StoreRules.Name(buyer)} ({how}).");
        await Db.SaveChangesAsync();

        return Done("Vale guardado.", nameof(Customer), new { id = buyer.CustomerId });
    }

    // Prorroga o reactivacion de un vale
    [HttpPost]
    public async Task<IActionResult> Extend(int id, int voucherId, int days, string? adminPassword)
    {
        var voucher = await Db.Vouchers.Include(v => v.Customer)
            .FirstOrDefaultAsync(v => v.VoucherId == voucherId && v.CustomerId == id && v.RemainingAmount > 0);

        if (voucher == null || days is < 1 or > 365)
            return NotFound();

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator, Roles.Supervisor);

        if (!ok)
            return Back(NeedsPassword, nameof(Customer), new { id });

        var current = StoreRules.ToStoreDate(voucher.ExpirationDate);
        var from = current > StoreRules.Today ? current : StoreRules.Today;
        voucher.ExpirationDate = StoreRules.FromDate(from.AddDays(days));

        if (voucher.Status == VoucherStatus.Expired)
            voucher.Status = voucher.RemainingAmount < voucher.OriginalAmount ? VoucherStatus.PartiallyUsed : VoucherStatus.Active;

        Store.Log(User, "Prórroga de vale", $"Vale {voucherId} de {StoreRules.Name(voucher.Customer)}: {days} días más.", admin);
        await Db.SaveChangesAsync();

        return Done($"Vale vigente hasta el {StoreRules.Date(voucher.ExpirationDate)}.", nameof(Customer), new { id });
    }

    // Regresar dinero: solo el administrador, en casos muy fuertes
    [HttpPost]
    public async Task<IActionResult> Refund(int id, decimal amount, string? reason, string? adminPassword)
    {
        var customer = await Db.Customers.Include(c => c.Vouchers).FirstOrDefaultAsync(c => c.CustomerId == id);

        if (customer == null)
            return NotFound();

        reason = TextRules.Sentence(reason);

        if (!ValidMoney(amount) || amount <= 0 || reason == null || reason.Length > 200)
            return Back("Escribe cuánto se regresa y por qué.", nameof(Customer), new { id });

        var (ok, admin) = await Store.AuthorizeAsync(User, adminPassword, Roles.Administrator);

        if (!ok)
            return Back(NeedsPassword, nameof(Customer), new { id });

        if (Store.SpendVoucher(customer, amount, "Devolución de dinero", null) == null)
            return Back("No tiene tanto vigente. Si el vale venció, primero reactívalo.", nameof(Customer), new { id });

        Store.Log(User, "Dinero devuelto", $"{StoreRules.Money(amount)} a {StoreRules.Name(customer)}. {reason}", admin);
        await Db.SaveChangesAsync();

        return Done($"Devolución registrada: entrega {StoreRules.Money(amount)}.", nameof(Customer), new { id });
    }
}
