using Atlas.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Data;

/// <summary>
/// En una base nueva, admin trae un hash de fabrica cuya contrasena nadie conoce.
/// Si se configura Atlas:AdminPassword, se usa como contrasena inicial.
/// Nunca reemplaza una contrasena que ya se haya cambiado.
/// </summary>
public static class AdminBootstrap
{
    private const int MinimumLength = 10;

    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var password = configuration["Atlas:AdminPassword"];

        if (string.IsNullOrWhiteSpace(password))
            return;

        if (password.Length < MinimumLength)
        {
            logger.LogWarning("Atlas:AdminPassword ignorada: necesita al menos {Length} caracteres.", MinimumLength);
            return;
        }

        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AtlasDbContext>();

        var admin = await context.Users.FirstOrDefaultAsync(u =>
            u.Username == "admin" && u.PasswordHash == UserConfiguration.SeedPasswordHash);

        if (admin == null)
            return;

        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 12);
        await context.SaveChangesAsync();

        logger.LogInformation("Contraseña inicial de admin configurada.");
    }
}
