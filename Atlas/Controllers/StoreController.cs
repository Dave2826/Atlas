using Atlas.Data;
using Atlas.Models.Shared;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public abstract class StoreController : Controller
{
    protected const decimal MaxMoney = 1_000_000m;
    protected const string NeedsPassword = "Este cambio necesita la contraseña del administrador.";

    protected readonly AtlasDbContext Db;
    protected readonly StoreService Store;

    protected StoreController(AtlasDbContext db, StoreService store)
    {
        Db = db;
        Store = store;
    }

    // Si dos personas cambian lo mismo a la vez, la segunda lo vuelve a intentar
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var result = await next();

        if (result.Exception is DbUpdateConcurrencyException && !result.ExceptionHandled)
        {
            result.ExceptionHandled = true;
            TempData["ErrorMessage"] = "Alguien más cambió esto al mismo tiempo. Revisa e intenta otra vez.";
            result.Result = RedirectToAction("Index");
        }
    }

    protected static bool ValidMoney(decimal amount) =>
        amount >= 0 && amount <= MaxMoney && decimal.Round(amount, 2) == amount;

    protected IActionResult Back(string error, string action, object? values = null)
    {
        TempData["ErrorMessage"] = error;
        return RedirectToAction(action, values);
    }

    protected IActionResult Done(string message, string action, object? values = null)
    {
        TempData["SuccessMessage"] = message;
        return RedirectToAction(action, values);
    }

    protected static string Ids(IEnumerable<int> ids) => string.Join(",", ids);

    protected static List<int> ParseIds(string? ids) =>
        (ids ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(v => int.TryParse(v, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
}
