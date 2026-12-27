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
