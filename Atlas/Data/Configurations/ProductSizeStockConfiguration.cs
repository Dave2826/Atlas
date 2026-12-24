using Atlas.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Atlas.Data.Configurations;

public class ProductSizeStockConfiguration : IEntityTypeConfiguration<ProductSizeStock>
{
    public void Configure(EntityTypeBuilder<ProductSizeStock> builder)
    {
        builder.HasKey(pss => pss.ProductSizeStockId);

        builder.Property(pss => pss.Size)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(pss => pss.Color)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("Único");

        // Un renglon por talla y color de cada producto
        builder.HasIndex(pss => new { pss.ProductId, pss.Size, pss.Color })
            .IsUnique();

        builder.ToTable(t => t.HasCheckConstraint("CK_ProductSizeStocks_Quantity", "\"Quantity\" >= 0"));

        builder.HasOne(pss => pss.Product)
            .WithMany(p => p.ProductSizeStocks)
            .HasForeignKey(pss => pss.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}