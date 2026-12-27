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

    public AuthController(AtlasDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == model.Username);

        if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Usuario inactivo.");
            return View(model);
        }

        await HttpContext.SignInAsync(SessionValidator.CreatePrincipal(user, user.Role.Name));

        user.LastLoginAt = DateTime.UtcNow;

        var today = StoreRules.StartUtc(StoreRules.Today);

        if (!await _context.Shifts.AnyAsync(s => s.UserId == user.UserId && s.Start >= today))
            _context.Shifts.Add(new Shift { UserId = user.UserId });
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
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login");
    }
}