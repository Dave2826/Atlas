using Atlas.Models.Entities;

namespace Atlas.Models.ViewModels;

public record CustomerOption(int Id, string Name, decimal Balance);

// Cliente elegido de la lista, o los datos de uno nuevo
public class CustomerChoice
{
    public int? CustomerId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
}

public class RentModel
{
    public DateOnly Today { get; set; }
    public decimal Goal { get; set; }
    public decimal Saved { get; set; }
    public bool Example { get; set; }
    public List<Atlas.Models.Entities.RentSaving> Entries { get; set; } = new();
    public List<(DateOnly Month, decimal Saved, decimal Goal)> Past { get; set; } = new();

    public decimal Missing => Math.Max(0, Goal - Saved);
    public int Percent => (int)Math.Min(100, Math.Floor(Saved * 100 / Goal));
}

public class ExchangeModel
{
    public Atlas.Models.Entities.Sale Sale { get; set; } = null!;
    public Atlas.Models.Entities.SaleDetail Returned { get; set; } = null!;
    public List<Atlas.Models.Entities.ProductPiece> Pieces { get; set; } = new();
    public bool Late { get; set; }
}

public class PiecePickerModel
{
    public List<ProductPiece> Pieces { get; set; } = new();
    public string Controller { get; set; } = string.Empty;
    public int? OrderId { get; set; }
}
