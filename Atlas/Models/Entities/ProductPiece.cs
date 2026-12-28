using Atlas.Models.Enums;

namespace Atlas.Models.Entities;

// Una prenda fisica. Cada una tiene su propio codigo de etiqueta
public class ProductPiece
{
    public int ProductPieceId { get; set; }

    public int ProductSizeStockId { get; set; }

    public PieceStatus Status { get; set; } = PieceStatus.Available;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Cuando se dio de baja por mala: su costo es perdida de la tienda
    public DateTime? WrittenOffAt { get; set; }

    public ProductSizeStock ProductSizeStock { get; set; } = null!;
}
