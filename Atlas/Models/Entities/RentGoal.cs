namespace Atlas.Models.Entities;

// Cuanto se necesita juntar para la renta desde ese mes (dia 1)
public class RentGoal
{
    public DateOnly Month { get; set; }

    public decimal Amount { get; set; }
}
