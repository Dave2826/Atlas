using Atlas.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Atlas.Data.Configurations;

public class ProductPieceConfiguration : IEntityTypeConfiguration<ProductPiece>
{
    public void Configure(EntityTypeBuilder<ProductPiece> builder)
    {
        builder.HasKey(p => p.ProductPieceId);

        builder.HasOne(p => p.ProductSizeStock)
            .WithMany(s => s.Pieces)
            .HasForeignKey(p => p.ProductSizeStockId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
