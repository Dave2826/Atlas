namespace Atlas.Models.Entities;

public class CashSession
{
    public int CashSessionId { get; set; }

    public int UserId { get; set; }

    // Una caja por dia de la tienda
    public DateOnly Day { get; set; }

    public decimal OpeningAmount { get; set; }

    public decimal ClosingAmount { get; set; }

    public DateTime OpenedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public string? ClosedBy { get; set; }

    // Lo que debia haber al cerrar, segun lo cobrado
    public decimal? ExpectedAmount { get; set; }

    // Cambio que quedo para el dia siguiente
    public decimal? LeftForChange { get; set; }

    public string? Note { get; set; }

    // Efectivo que se movio despues del cierre; se calcula al consultar
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal AfterClose { get; set; }

    // Navigation Properties

    public User User { get; set; } = null!;

    public ICollection<Expense> Expenses { get; set; }
        = new List<Expense>();
}