using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Atlas.Models.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Data;

/// <summary>
/// Crea la identidad de la sesion y la revisa en cada peticion: se cierra si el usuario
/// fue desactivado, cambio de rol o cambio de contrasena.
/// </summary>
public static class SessionValidator
{
    private const string PasswordStampClaim = "atlas:password-stamp";

    public static ClaimsPrincipal CreatePrincipal(User user, string roleName)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, roleName),
            new(PasswordStampClaim, Stamp(user.PasswordHash))
        };

        return new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
        var stamp = context.Principal?.FindFirstValue(PasswordStampClaim);
        var db = context.HttpContext.RequestServices.GetRequiredService<AtlasDbContext>();

        var passwordHash = int.TryParse(idClaim, out var userId)
            ? await db.Users
                .Where(u => u.UserId == userId && u.IsActive && u.Role.Name == role)
                .Select(u => u.PasswordHash)
                .FirstOrDefaultAsync()
            : null;

        if (passwordHash != null && stamp == Stamp(passwordHash))
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    // La cookie guarda una huella del hash, nunca el hash
    private static string Stamp(string passwordHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));
}
