using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using BCrypt.Net;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class AuthController : Controller
{
    private readonly AtlasDbContext _context;

    // Desde una misma conexion se permiten mas errores porque la comparten varias personas
    private const int MaxPerConnection = 30;

    private static readonly Lazy<string> NoUserHash = new(() => BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"), 12));

    private readonly Atlas.Services.AttemptLimiter _limiter;

    public AuthController(AtlasDbContext context, Atlas.Services.AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var connection = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "?";
        var key = $"{connection}|{model.Username}";
        // Primero la conexion: si ya se paso, no se guarda nada mas por cada nombre que pruebe
        var allowed = _limiter.Begin(connection, MaxPerConnection) > 0;
        var attempt = allowed ? _limiter.Begin(key) : 0;

        if (allowed && attempt == 0)
            _limiter.Undo(connection);

        if (attempt == 0)
        {
            var wait = Math.Max(_limiter.MinutesLeft(key), _limiter.MinutesLeft(connection, MaxPerConnection));
            ModelState.AddModelError("", $"Demasiados intentos. Espera {StoreRules.Count(wait, "minuto", "minutos")}.");
            return View(model);
        }

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == model.Username);

        // Se compara siempre, exista o no el usuario: el tiempo de respuesta no dice cuales nombres existen
        var matches = BCrypt.Net.BCrypt.Verify(model.Password, user?.PasswordHash ?? NoUserHash.Value);

        if (user == null || !matches)
        {
            if (attempt == Atlas.Services.AttemptLimiter.MaxFailures)
            {
                var name = model.Username.Length > 50 ? model.Username[..50] : model.Username;
                _context.AuditEntries.Add(new AuditEntry
                {
                    Username = name,
                    Action = "Entrada bloqueada",
                    Detail = $"{Atlas.Services.AttemptLimiter.MaxFailures} contraseñas incorrectas seguidas."
                });
                await _context.SaveChangesAsync();
            }

            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Usuario inactivo.");
            return View(model);
        }

        _limiter.Reset(key);
        _limiter.Undo(connection);

        await HttpContext.SignInAsync(SessionValidator.CreatePrincipal(user, user.Role.Name));

        user.LastLoginAt = DateTime.UtcNow;

        var today = StoreRules.StartUtc(StoreRules.Today);

        if (!await _context.Shifts.AnyAsync(s => s.UserId == user.UserId && s.Start >= today))
        {
            var shift = new Shift { UserId = user.UserId };
            _context.Shifts.Add(shift);
            await _context.SaveChangesAsync();
            TempData["ShiftId"] = shift.ShiftId;
        }
        else
            await _context.SaveChangesAsync();

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await Atlas.Data.SessionValidator.EndSessionsAsync(_context, User);
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login");
    }
}