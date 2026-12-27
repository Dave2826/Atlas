using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

// Gastos de la tienda. El cajero no los registra; lo que sale de la caja se anota en Caja
[Authorize(Roles = Roles.Administrator + "," + Roles.Supervisor)]
public class ExpenseController : StoreController
{
    public ExpenseController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var today = StoreRules.Today;
        var range = DateRange.Of(from, to, new DateOnly(today.Year, today.Month, 1));
        var query = Db.Expenses.Where(e => e.Day >= range.From && e.Day <= range.To);

        // El supervisor solo ve lo que el anoto
        if (!User.IsInRole(Roles.Administrator))
            query = query.Where(e => e.Username == User.Identity!.Name);

        return View(new ExpenseModel
        {
            Today = today,
            Range = range,
            Expenses = await query.OrderByDescending(e => e.Day).ThenByDescending(e => e.ExpenseId).ToListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(decimal amount, string? category, DateOnly? day, string? description)
    {
        description = TextRules.Sentence(description);

        if (!ValidMoney(amount) || amount <= 0 || !StoreRules.ExpenseCategories.Contains(category) || description?.Length > 200)
            return Back("Escribe cuánto fue y elige en qué.", nameof(Index));

        var date = day ?? StoreRules.Today;

        if (date > StoreRules.Today)
            return Back("La fecha no puede ser futura.", nameof(Index));

        Db.Expenses.Add(new Expense
        {
            Amount = amount,
            Category = category!,
            Day = date,
            Description = description ?? category!,
            Username = User.Identity!.Name!
        });
        Store.Log(User, "Gasto", $"{StoreRules.Money(amount)} en {category}, {StoreRules.Date(date)}.");
        await Db.SaveChangesAsync();

        return Done($"Gasto de {StoreRules.Money(amount)} anotado.", nameof(Index));
    }

    // No se borra: queda cancelado. Lo que salio de la caja no se toca, para que la caja cuadre
    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Cancel(int id)
    {
        var expense = await Db.Expenses.FirstOrDefaultAsync(e => e.ExpenseId == id);

        if (expense == null || expense.CancelledAt != null || expense.CashSessionId != null)
            return Back("Ese gasto no se puede quitar.", nameof(Index));

        expense.CancelledAt = DateTime.UtcNow;
        Store.Log(User, "Gasto quitado", $"{StoreRules.Money(expense.Amount)} en {expense.Category}, {StoreRules.Date(expense.Day)}.");
        await Db.SaveChangesAsync();

        return Done("Gasto quitado.", nameof(Index));
    }
}
