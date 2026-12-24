using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Atlas.Data.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(r => r.RoleId);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(100);

        // Seed data
        builder.HasData(
            new Role
            {
                RoleId = 1,
                Name = Roles.Administrator
            },
            new Role
            {
                RoleId = 2,
                Name = Roles.Cashier
            },
            new Role
            {
                RoleId = 3,
                Name = Roles.Supervisor
            }
        );

        // Prevent cascade delete from Role -> Users
        
    }
}
