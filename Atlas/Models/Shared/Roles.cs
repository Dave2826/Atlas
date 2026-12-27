using System.Security.Claims;

namespace Atlas.Models.Shared;

/// <summary>
/// Nombres de los roles tal como estan en la base de datos, y quien puede hacer que.
/// </summary>
public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Supervisor = "Supervisor";
    public const string Cashier = "Cajero";

    /// <summary>Pueden crear, editar y desactivar productos y catalogos.</summary>
    public const string CatalogEditors = Administrator + "," + Supervisor;

    /// <summary>Como se lee el rol en pantalla.</summary>
    public static string Display(string role) => role == Administrator ? "Administrador" : role;

    public static bool CanEditCatalogs(this ClaimsPrincipal user) =>
        user.IsInRole(Administrator) || user.IsInRole(Supervisor);
}
