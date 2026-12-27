namespace Atlas.Models.Entities;

// Dinero apartado un dia para la renta. No se borra: se marca como quitado
public class RentSaving
{
    public int RentSavingId { get; set; }

    public DateOnly Day { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAt { get; set; }
}
