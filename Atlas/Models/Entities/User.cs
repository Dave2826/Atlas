namespace Atlas.Models.Entities;

public class User
{
    public int UserId { get; set; }

    public int RoleId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // Navigation Property
    public Role Role { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    // Permiso temporal para dar de alta productos (UTC). Lo da el administrador
    public DateTime? ProductAccessUntil { get; set; }

    // Sube al cerrar sesion: las cookies anteriores dejan de servir
    public int SessionVersion { get; set; }
}