using System.Security.Claims;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize(Roles = Roles.Administrator)]
public class UserController : Controller
{
    private readonly AtlasDbContext _context;

    private const int MaxAccessHours = 12;

    private readonly StoreService _store;

    public UserController(AtlasDbContext context, StoreService store)
    {
        _context = context;
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _context.Users
            .OrderBy(u => u.Username)
            .Select(u => new UserListItem
            {
                UserId = u.UserId,
                Username = u.Username,
                RoleName = u.Role.Name,
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                ProductAccessUntil = u.ProductAccessUntil
            })
            .ToListAsync();

        users.ForEach(u => u.RoleName = Roles.Display(u.RoleName));
        ViewBag.CurrentUserId = CurrentUserId();

        return View(users);
    }

    public async Task<IActionResult> Create()
    {
        await LoadRolesAsync();
        return View(new UserCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        var username = model.Username?.Trim() ?? string.Empty;

        if (await _context.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower()))
            ModelState.AddModelError(nameof(model.Username), "Ya existe un usuario con ese nombre.");

        if (!await _context.Roles.AnyAsync(r => r.RoleId == model.RoleId))
            ModelState.AddModelError(nameof(model.RoleId), "Selecciona un rol.");

        if (!ModelState.IsValid)
        {
            await LoadRolesAsync();
            return View(model);
        }

        _context.Users.Add(new User
        {
            Username = username,
            RoleId = model.RoleId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password, 12)
        });
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await _context.Users.FindAsync(id);

        // Nadie cambia su propio rol: evita quedarse sin administrador
        if (user == null || user.UserId == CurrentUserId())
            return NotFound();

        await LoadRolesAsync();
        return View(new UserRoleViewModel { UserId = user.UserId, Username = user.Username, RoleId = user.RoleId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserRoleViewModel model)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null || user.UserId == CurrentUserId())
            return NotFound();

        if (!await _context.Roles.AnyAsync(r => r.RoleId == model.RoleId))
        {
            model.UserId = user.UserId;
            model.Username = user.Username;
            ModelState.AddModelError(nameof(model.RoleId), "Selecciona un rol.");
            await LoadRolesAsync();
            return View(model);
        }

        user.RoleId = model.RoleId;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Password(int id)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound();

        return View(new UserPasswordViewModel { UserId = user.UserId, Username = user.Username });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(int id, UserPasswordViewModel model)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound();

        // El nombre no viene del formulario
        ModelState.Remove(nameof(model.Username));

        if (!ModelState.IsValid)
        {
            model.UserId = user.UserId;
            model.Username = user.Username;
            return View(model);
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password, 12);
        await _context.SaveChangesAsync();

        // Las demas sesiones de este usuario se cierran solas. Si es la propia, se renueva esta.
        if (user.UserId == CurrentUserId())
        {
            await HttpContext.SignInAsync(
                SessionValidator.CreatePrincipal(user, User.FindFirstValue(ClaimTypes.Role)!));
        }

        TempData["SuccessMessage"] = $"Contraseña de {user.Username} actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        var user = await _context.Users.FindAsync(id);

        // Nadie se desactiva a si mismo
        if (user == null || user.UserId == CurrentUserId())
            return NotFound();

        user.IsActive = active;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Permiso temporal para que un trabajador de confianza de de alta productos
    public async Task<IActionResult> Access(int id)
    {
        var user = await CashierAsync(id);

        return user == null ? NotFound() : View(user);
    }

    // Con un boton de horas, o hasta la hora de hoy que se escriba
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Access(int id, int? hours, TimeOnly? until)
    {
        var user = await CashierAsync(id);

        if (user == null)
            return NotFound();

        var now = DateTime.UtcNow;
        DateTime? end = hours is >= 1 and <= MaxAccessHours
            ? now.AddHours(hours.Value)
            : hours == null && until != null
                ? StoreRules.StartUtc(StoreRules.Today).Add(until.Value.ToTimeSpan())
                : null;

        if (end == null || end <= now)
        {
            TempData["ErrorMessage"] = "Elige cuántas horas, o escribe una hora de hoy que todavía no pase.";
            return RedirectToAction(nameof(Access), new { id });
        }

        user.ProductAccessUntil = end;
        _store.Log(User, "Permiso de altas", $"{user.Username}: puede dar de alta productos hasta las {StoreRules.Time(end.Value)}.");
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"{user.Username} puede dar de alta productos hasta las {StoreRules.Time(end.Value)}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAccess(int id)
    {
        var user = await CashierAsync(id);

        if (user == null)
            return NotFound();

        user.ProductAccessUntil = null;
        _store.Log(User, "Permiso de altas", $"{user.Username}: se quitó el permiso.");
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Se quitó el permiso de {user.Username}.";
        return RedirectToAction(nameof(Index));
    }

    // La encargada y el administrador no necesitan permiso
    private Task<User?> CashierAsync(int id) =>
        _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.IsActive && u.Role.Name == Roles.Cashier);

    private int CurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task LoadRolesAsync()
    {
        var roles = await _context.Roles.OrderBy(r => r.RoleId).ToListAsync();

        ViewBag.Roles = new SelectList(
            roles.Select(r => new { r.RoleId, Name = Roles.Display(r.Name) }),
            "RoleId",
            "Name");
    }
}
