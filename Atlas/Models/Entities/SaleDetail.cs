namespace Atlas.Models.Entities;

public class SaleDetail
{
    public int SaleDetailId { get; set; }

    public int SaleId { get; set; }

    public int ProductSizeStockId { get; set; }

    public int? ProductPieceId { get; set; }

    public ProductPiece? ProductPiece { get; set; }

    // Si la prenda se devolvio, cuando fue
    public DateTime? ReturnedAt { get; set; }

    // Regreso porque salio mala: no vuelve a la venta y la tienda absorbe su costo
    public bool Defective { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Subtotal { get; set; }

    // Navigation Properties

    public Sale Sale { get; set; } = null!;

    public ProductSizeStock ProductSizeStock { get; set; } = null!;
}