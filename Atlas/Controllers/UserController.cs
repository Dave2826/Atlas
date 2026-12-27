using System.Security.Claims;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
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

    public UserController(AtlasDbContext context)
    {
        _context = context;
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
                LastLoginAt = u.LastLoginAt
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
