using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize(Roles = Roles.Administrator)]
public class RentController : StoreController
{
    public RentController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index()
    {
        var today = StoreRules.Today;
        var month = FirstDay(today);
        var (goal, saved, example) = await Store.RentAsync(month);
        var entries = await Db.RentSavings.Where(s => s.CancelledAt == null)
            .OrderByDescending(s => s.Day).ThenByDescending(s => s.RentSavingId).ToListAsync();

        var model = new RentModel
        {
            Today = today,
            Goal = goal,
            Saved = saved,
            Example = example,
            Entries = entries.Where(s => s.Day >= month).ToList()
        };

        foreach (var past in entries.Where(s => s.Day < month).GroupBy(s => FirstDay(s.Day)).Take(6))
            model.Past.Add((past.Key, past.Sum(s => s.Amount), (await Store.RentAsync(past.Key)).Goal));

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Save(decimal amount, DateOnly? day)
    {
        var today = StoreRules.Today;
        var date = day ?? today;

        if (!ValidMoney(amount) || amount <= 0)
            return Back("Escribe cuánto guardaste.", nameof(Index));

        if (date > today || date < FirstDay(today))
            return Back("La fecha debe ser de este mes y no puede ser futura.", nameof(Index));

        Db.RentSavings.Add(new RentSaving { Day = date, Amount = amount });
        Store.Log(User, "Renta", $"Guardó {StoreRules.Money(amount)} del {StoreRules.Date(date)}.");
        await Db.SaveChangesAsync();

        // La pantalla deja caer las monedas solo despues de guardar
        TempData["Coins"] = true;

        return Done($"Anotado: {StoreRules.Money(amount)}.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var entry = await Db.RentSavings.FirstOrDefaultAsync(s => s.RentSavingId == id && s.CancelledAt == null);

        if (entry == null)
            return NotFound();

        entry.CancelledAt = DateTime.UtcNow;
        Store.Log(User, "Renta", $"Quitó {StoreRules.Money(entry.Amount)} del {StoreRules.Date(entry.Day)}.");
        await Db.SaveChangesAsync();

        return Done($"Se quitó {StoreRules.Money(entry.Amount)}.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Goal(decimal amount)
    {
        if (!ValidMoney(amount) || amount <= 0)
            return Back("Escribe cuánto se paga de renta.", nameof(Index));

        var month = FirstDay(StoreRules.Today);
        var goal = await Db.RentGoals.FindAsync(month);

        if (goal == null)
            Db.RentGoals.Add(new RentGoal { Month = month, Amount = amount });
        else
            goal.Amount = amount;

        Store.Log(User, "Renta", $"Meta de {StoreRules.Money(amount)}.");
        await Db.SaveChangesAsync();

        return Done("Meta guardada.", nameof(Index));
    }

    private static DateOnly FirstDay(DateOnly day) => new(day.Year, day.Month, 1);
}
