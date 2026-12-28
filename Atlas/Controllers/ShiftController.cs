using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class ShiftController : StoreController
{
    public ShiftController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    // El administrador ve a todos; los demas, solo lo suyo
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var range = DateRange.Of(from, to, StoreRules.Today.AddDays(-6));
        var start = StoreRules.StartUtc(range.From);
        var end = StoreRules.StartUtc(range.To.AddDays(1));
        var query = Db.Shifts.Include(s => s.User).Where(s => s.Start >= start && s.Start < end);

        if (!User.IsInRole(Roles.Administrator))
        {
            var username = User.Identity!.Name;
            query = query.Where(s => s.User.Username == username);
        }

        return View(new ShiftModel { Range = range, Shifts = await query.OrderByDescending(s => s.Start).ToListAsync() });
    }

    [HttpPost]
    public async Task<IActionResult> Start()
    {
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);

        if (user == null)
            return Forbid();

        if (await Store.OpenShiftAsync(user.Username) == null)
        {
            var shift = new Shift { UserId = user.UserId };
            Db.Shifts.Add(shift);
            await Db.SaveChangesAsync();
            TempData["ShiftId"] = shift.ShiftId;
        }

        return RedirectToAction("Index", "Home");
    }

    // Marca la salida y cierra la sesion, para que la siguiente persona entre con su cuenta
    [HttpPost]
    public async Task<IActionResult> End()
    {
        var shift = await Store.OpenShiftAsync(User.Identity!.Name!);

        if (shift != null)
        {
            shift.End = DateTime.UtcNow;
            await Db.SaveChangesAsync();
            // El recuadro con la salida se ve en la pantalla de entrar
            TempData["ShiftId"] = shift.ShiftId;
        }

        await HttpContext.SignOutAsync();

        return RedirectToAction("Login", "Auth");
    }
}
