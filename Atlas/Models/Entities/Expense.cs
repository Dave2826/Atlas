namespace Atlas.Models.Entities;

public class Expense
{
    public int ExpenseId { get; set; }

    // Vacio cuando el gasto no salio de la caja
    public int? CashSessionId { get; set; }

    public DateOnly Day { get; set; }

    public string Category { get; set; } = "Otros";

    public DateTime? CancelledAt { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Username { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Property

    public CashSession? CashSession { get; set; }
}