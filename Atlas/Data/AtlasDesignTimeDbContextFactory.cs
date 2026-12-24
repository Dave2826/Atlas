using Atlas.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Atlas.Data;

public class AtlasDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AtlasDbContext>
{
    public AtlasDbContext CreateDbContext(string[] args)
    {
        DotEnv.Load(Directory.GetCurrentDirectory());

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException(
                "Falta ConnectionStrings__DefaultConnection. Copia .env.example como .env.");

        var optionsBuilder = new DbContextOptionsBuilder<AtlasDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AtlasDbContext(optionsBuilder.Options);
    }
}
