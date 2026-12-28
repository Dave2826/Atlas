using Atlas.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Atlas.Data.Configurations;

public class PreprintedLabelConfiguration : IEntityTypeConfiguration<PreprintedLabel>
{
    public void Configure(EntityTypeBuilder<PreprintedLabel> builder)
    {
        builder.HasKey(l => l.Number);
        // El numero se aparta de la secuencia de las prendas, no lo genera esta tabla
        builder.Property(l => l.Number).ValueGeneratedNever();
        builder.Property(l => l.Size).HasMaxLength(20);
    }
}
