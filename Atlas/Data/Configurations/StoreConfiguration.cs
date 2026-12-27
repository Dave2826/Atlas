using Atlas.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Atlas.Data.Configurations;

// Venta, apartado, pedido y vale. Los "concurrency token" evitan vender o gastar dos veces lo mismo
public class StoreConfiguration :
    IEntityTypeConfiguration<LayawayItem>,
    IEntityTypeConfiguration<Sale>,
    IEntityTypeConfiguration<CashSession>,
    IEntityTypeConfiguration<Expense>,
    IEntityTypeConfiguration<RentGoal>,
    IEntityTypeConfiguration<RentSaving>,
    IEntityTypeConfiguration<SaleDetail>,
    IEntityTypeConfiguration<SpecialOrder>,
    IEntityTypeConfiguration<ProductPiece>,
    IEntityTypeConfiguration<ProductSizeStock>,
    IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<LayawayItem> builder) =>
        builder.HasOne(i => i.ProductPiece).WithMany().HasForeignKey(i => i.ProductPieceId).OnDelete(DeleteBehavior.Restrict);

    public void Configure(EntityTypeBuilder<CashSession> builder)
    {
        builder.HasIndex(c => c.Day).IsUnique();
        builder.Property(c => c.OpeningAmount).HasPrecision(10, 2);
        builder.Property(c => c.ClosingAmount).HasPrecision(10, 2);
        builder.Property(c => c.ExpectedAmount).HasPrecision(10, 2);
        builder.Property(c => c.LeftForChange).HasPrecision(10, 2);
    }

    public void Configure(EntityTypeBuilder<Expense> builder) =>
        builder.Property(e => e.Amount).HasPrecision(10, 2);

    public void Configure(EntityTypeBuilder<RentGoal> builder)
    {
        builder.HasKey(g => g.Month);
        builder.Property(g => g.Amount).HasPrecision(10, 2);
    }

    public void Configure(EntityTypeBuilder<RentSaving> builder) =>
        builder.Property(s => s.Amount).HasPrecision(10, 2);

    public void Configure(EntityTypeBuilder<Sale> builder) =>
        builder.Property(s => s.CashReceived).HasPrecision(10, 2);

    public void Configure(EntityTypeBuilder<SaleDetail> builder) =>
        builder.HasOne(d => d.ProductPiece).WithMany().HasForeignKey(d => d.ProductPieceId).OnDelete(DeleteBehavior.Restrict);

    public void Configure(EntityTypeBuilder<SpecialOrder> builder)
    {
        builder.HasOne(o => o.ProductPiece).WithMany().HasForeignKey(o => o.ProductPieceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(o => o.ProductType).WithMany().HasForeignKey(o => o.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProductPiece> builder) =>
        builder.Property(p => p.Status).IsConcurrencyToken();

    public void Configure(EntityTypeBuilder<ProductSizeStock> builder) =>
        builder.Property(s => s.Quantity).IsConcurrencyToken();

    public void Configure(EntityTypeBuilder<Voucher> builder) =>
        builder.Property(v => v.RemainingAmount).IsConcurrencyToken();
}
