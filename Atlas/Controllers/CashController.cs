using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

// Caja del dia: cualquiera la abre y la cierra; todo queda con su nombre
public class CashController : StoreController
{
    public CashController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var today = StoreRules.Today;
        var range = DateRange.Of(from, to, today.AddDays(-13));
        var model = new CashModel
        {
            Today = today,
            Session = await Store.CashAsync(today),
            Money = await Store.CashDayAsync(today),
            Range = range
        };

        if (model.Session != null)
            await Store.MarkAfterCloseAsync(new[] { model.Session });

        // Un dia que nadie cerro: el mas antiguo primero
        model.Pending = await Db.CashSessions.Include(x => x.User).Include(x => x.Expenses)
            .Where(x => x.Day < today && x.ClosedAt == null)
            .OrderBy(x => x.Day).FirstOrDefaultAsync();

        if (model.Pending != null && User.IsInRole(Roles.Administrator))
        {
            var money = await Store.CashDayAsync(model.Pending.Day);
            model.PendingExpected = model.Pending.OpeningAmount + money.Cash + money.Deposits - money.Refunds
                - model.Pending.Expenses.Sum(e => e.Amount);
        }

        // Los dias anteriores solo los ve el administrador
        if (User.IsInRole(Roles.Administrator))
        {
            model.History = await Db.CashSessions.Include(c => c.User).Include(c => c.Expenses)
                .Where(c => c.Day >= range.From && c.Day <= range.To && c.Day < today)
                .OrderByDescending(c => c.Day).ToListAsync();
            await Store.MarkAfterCloseAsync(model.History);
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Open(decimal? amount, string? note)
    {
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);

        if (user == null)
            return Forbid();

        if (amount == null || !ValidMoney(amount.Value))
            return Back("Cuenta el cambio y escribe cuánto hay (puede ser 0).", nameof(Index));

        note = TextRules.Sentence(note);

        if (note?.Length > 200)
            return Back("La nota es demasiado larga.", nameof(Index));

        var today = StoreRules.Today;

        if (await Db.CashSessions.AnyAsync(c => c.Day == today))
            return Back("La caja de hoy ya está abierta.", nameof(Index));

        Db.CashSessions.Add(new CashSession
        {
            Day = today,
            UserId = user.UserId,
            OpeningAmount = amount.Value,
            OpenedAt = DateTime.UtcNow,
            Note = note
        });

        var missing = StoreRules.FundShort(amount.Value);
        Store.Log(User, missing > 0 ? "Caja incompleta" : "Caja abierta",
            $"Abrió con {StoreRules.Money(amount.Value)}." + (missing > 0 ? $" Faltaban {StoreRules.Money(missing)}. {note}" : ""));
        await Db.SaveChangesAsync();

        return Done(missing > 0
            ? $"Caja abierta. Faltan {StoreRules.Money(missing)} para los {StoreRules.Money(StoreRules.CashFund)}; quedó reportado."
            : "Caja abierta.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Spend(decimal amount, string? category, string? description)
    {
        var session = await Store.CashAsync(StoreRules.Today);
        description = TextRules.Sentence(description);

        if (session == null || session.ClosedAt != null)
            return Back("La caja no está abierta.", nameof(Index));

        if (!ValidMoney(amount) || amount <= 0 || !StoreRules.ExpenseCategories.Contains(category) || description?.Length > 200)
            return Back("Escribe cuánto salió y elige para qué.", nameof(Index));

        description ??= category!;

        session.Expenses.Add(new Expense { Amount = amount, Category = category!, Day = session.Day, Description = description, Username = User.Identity!.Name! });
        Store.Log(User, "Salida de caja", $"{StoreRules.Money(amount)}: {description}.");
        await Db.SaveChangesAsync();

        return Done($"Anotada la salida de {StoreRules.Money(amount)}.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Close(decimal? counted, decimal? left, string? note, DateOnly? day = null)
    {
        // Sin fecha es la de hoy; con fecha, un dia que se quedo abierto
        var session = await Store.CashAsync(day ?? StoreRules.Today);

        if (session == null || session.ClosedAt != null || session.Day > StoreRules.Today)
            return Back("La caja no está abierta.", nameof(Index));

        var late = session.Day < StoreRules.Today ? $"Caja del {StoreRules.Date(session.Day)}, cerrada después. " : "";

        if (counted == null || left == null || !ValidMoney(counted.Value) || !ValidMoney(left.Value) || left > counted)
            return Back("Escribe cuánto contaste y cuánto dejas de cambio (no más de lo que hay).", nameof(Index));

        note = TextRules.Sentence(note);

        if (note?.Length > 200)
            return Back("La nota es demasiado larga.", nameof(Index));

        var money = await Store.CashDayAsync(session.Day);
        var expected = session.OpeningAmount + money.Cash + money.Deposits - money.Refunds - session.Expenses.Sum(e => e.Amount);

        session.ClosingAmount = counted.Value;
        session.ExpectedAmount = expected;
        session.LeftForChange = left;
        session.ClosedAt = DateTime.UtcNow;
        session.ClosedBy = User.Identity!.Name;
        session.Note = note ?? session.Note;

        var difference = counted.Value - expected;
        var missing = StoreRules.FundShort(left.Value);
        var result = difference == 0 ? "La caja cuadra."
            : difference > 0 ? $"Sobran {StoreRules.Money(difference)}."
            : $"Faltan {StoreRules.Money(-difference)}.";

        Store.Log(User, "Cierre de caja",
            $"{late}Contó {StoreRules.Money(counted.Value)}, debía haber {StoreRules.Money(expected)}. {result} Dejó {StoreRules.Money(left.Value)} de cambio. {note}");

        if (difference < 0)
            Store.Log(User, "Faltante en caja", $"{late}Faltaron {StoreRules.Money(-difference)} al cerrar.");

        if (missing > 0)
            Store.Log(User, "Caja incompleta", $"Dejó {StoreRules.Money(left.Value)} de cambio. Faltan {StoreRules.Money(missing)}.");

        await Db.SaveChangesAsync();

        return Done($"Caja cerrada. {result}" + (missing > 0 ? $" El cambio quedó incompleto por {StoreRules.Money(missing)}." : ""), nameof(Index));
    }

    // Si se cerro antes de tiempo, solo el administrador la vuelve a abrir
    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Reopen()
    {
        var session = await Store.CashAsync(StoreRules.Today);

        if (session?.ClosedAt == null)
            return Back("No hay un cierre que deshacer.", nameof(Index));

        session.ClosedAt = null;
        session.ClosedBy = null;
        session.ExpectedAmount = null;
        session.LeftForChange = null;
        session.ClosingAmount = 0;
        Store.Log(User, "Caja reabierta", "Se deshizo el cierre de hoy.");
        await Db.SaveChangesAsync();

        return Done("Caja abierta otra vez.", nameof(Index));
    }
}
