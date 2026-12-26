namespace Atlas.Models.Entities;

// Bitacora: quien hizo un cambio delicado y quien lo autorizo
public class AuditEntry
{
    public int AuditEntryId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string? AuthorizedBy { get; set; }

    public string Action { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
