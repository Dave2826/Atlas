using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Data;

/// <summary>
/// Cierra la sesion en la siguiente peticion si el usuario fue desactivado o cambio de rol.
/// </summary>
public static class SessionValidator
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
        var db = context.HttpContext.RequestServices.GetRequiredService<AtlasDbContext>();

        var stillValid = int.TryParse(idClaim, out var userId)
            && await db.Users.AnyAsync(u => u.UserId == userId && u.IsActive && u.Role.Name == role);

        if (stillValid)
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
