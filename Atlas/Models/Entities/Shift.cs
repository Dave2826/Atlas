namespace Atlas.Models.Entities;

// Horario: a que hora entro y salio cada quien
public class Shift
{
    public int ShiftId { get; set; }

    public int UserId { get; set; }

    public DateTime Start { get; set; } = DateTime.UtcNow;

    public DateTime? End { get; set; }

    public User User { get; set; } = null!;
}
