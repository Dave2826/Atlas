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
            new(PasswordStampClaim, Stamp(user.PasswordHash, user.SessionVersion))
        };

        return new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AtlasDbContext>();

        if (context.Principal != null && await IsCurrentAsync(db, context.Principal))
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public static async Task<bool> IsCurrentAsync(AtlasDbContext db, ClaimsPrincipal principal)
    {
        var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = principal.FindFirstValue(ClaimTypes.Role);

        if (!int.TryParse(idClaim, out var userId))
            return false;

        var user = await db.Users
            .Where(u => u.UserId == userId && u.IsActive && u.Role.Name == role)
            .Select(u => new { u.PasswordHash, u.SessionVersion })
            .FirstOrDefaultAsync();

        return user != null && principal.FindFirstValue(PasswordStampClaim) == Stamp(user.PasswordHash, user.SessionVersion);
    }

    /// <summary>Cierra la sesion de esta persona en todos los aparatos, tambien las cookies copiadas.</summary>
    public static async Task EndSessionsAsync(AtlasDbContext db, ClaimsPrincipal principal)
    {
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return;

        var user = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return;

        user.SessionVersion++;
        await db.SaveChangesAsync();
    }

    // La cookie guarda una huella del hash, nunca el hash
    private static string Stamp(string passwordHash, int version) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{passwordHash}:{version}")));
}
