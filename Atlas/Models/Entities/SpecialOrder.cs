using Atlas.Models.Enums;

namespace Atlas.Models.Entities;

public class SpecialOrder
{
    public int SpecialOrderId { get; set; }

    public int? CustomerId { get; set; }

    public int? LayawayItemId { get; set; }

    public SpecialOrderType OrderType { get; set; }

    public string RequestedItem { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public SpecialOrderStatus Status { get; set; }

    public int? ProductTypeId { get; set; }

    public ProductType? ProductType { get; set; }

    // Para cuando lo quiere el cliente
    public DateOnly? NeededBy { get; set; }

    public decimal? EstimatedPrice { get; set; }

    // Veces que se fue a buscar y no estaba
    public int Attempts { get; set; }

    // La prenda que llego para este pedido
    public int? ProductPieceId { get; set; }

    public ProductPiece? ProductPiece { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties

    public Customer? Customer { get; set; }

    public LayawayItem? LayawayItem { get; set; }
}