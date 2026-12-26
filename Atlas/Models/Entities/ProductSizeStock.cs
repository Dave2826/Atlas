using Atlas.Models.Enums;

namespace Atlas.Models.Entities;

public class ProductSizeStock
{
    public int ProductSizeStockId { get; set; }

    public int ProductId { get; set; }

    public string Size { get; set; } = string.Empty;

    public string Color { get; set; } = "Único";

    public int Quantity { get; set; }

    public decimal PriceAdjustment { get; set; }

    public ICollection<ProductPiece> Pieces { get; set; } = new List<ProductPiece>();

    public ProductSizeStockStatus Status { get; set; }

    // Navigation Properties

    public Product Product { get; set; } = null!;
}