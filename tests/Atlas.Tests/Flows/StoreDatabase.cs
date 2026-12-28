using System.Security.Claims;
using Atlas.Controllers;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Atlas.Tests.Flows;

/// <summary>
/// Un PostgreSQL desechable (necesita Docker). Las migraciones se aplican una vez a una plantilla
/// y cada prueba recibe su propia copia: nunca se toca la base de la tienda.
/// </summary>
public sealed class StoreDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _server = new PostgreSqlBuilder("postgres:18").Build();

    public async Task InitializeAsync()
    {
        await _server.StartAsync();

        await using var db = Context(ConnectionTo("plantilla"));
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _server.DisposeAsync().AsTask();

    public async Task<TestStore> NewStoreAsync()
    {
        var name = "prueba_" + Guid.NewGuid().ToString("N");

        await using var connection = new NpgsqlConnection(ConnectionTo("postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name} TEMPLATE plantilla", connection);
        await command.ExecuteNonQueryAsync();

        var store = new TestStore(ConnectionTo(name));
        await store.SeedAsync();

        return store;
    }

    private string ConnectionTo(string database) =>
        new NpgsqlConnectionStringBuilder(_server.GetConnectionString()) { Database = database, Pooling = false }.ConnectionString;

    internal static AtlasDbContext Context(string connection) =>
        new(new DbContextOptionsBuilder<AtlasDbContext>().UseNpgsql(connection).Options);
}

/// <summary>La base de una prueba. Cada accion usa un contexto nuevo, igual que cada peticion real.</summary>
public sealed class TestStore(string connection)
{
    // Se inventa en cada corrida: ninguna contrasena queda escrita en el repositorio
    public static readonly string AdminPassword = Guid.NewGuid().ToString("N");

    public const string Admin = "admin";
    public const string Cashier = "trabajadora";

    private readonly AttemptLimiter _limiter = new(TimeProvider.System);

    public AtlasDbContext Db() => StoreDatabase.Context(connection);

    public async Task SeedAsync()
    {
        await using var db = Db();
        var admin = await db.Users.SingleAsync(u => u.Username == Admin);
        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(AdminPassword, 4);
        db.Users.Add(new User { Username = Cashier, PasswordHash = "sin-uso", RoleId = 2 });
        await db.SaveChangesAsync();
    }

    /// <summary>Prendas iguales, disponibles y con precio. Regresa sus codigos.</summary>
    public async Task<int[]> PiecesAsync(decimal price, int count = 1)
    {
        await using var db = Db();
        var stock = new ProductSizeStock
        {
            Size = "4",
            Color = "Azul",
            Quantity = count,
            Product = new Product
            {
                Name = "Vestido " + Guid.NewGuid().ToString("N"),
                Brand = new Brand { Name = "Marca " + Guid.NewGuid().ToString("N") },
                ProductType = new ProductType { Name = "Tipo " + Guid.NewGuid().ToString("N") },
                SalePrice = price
            }
        };

        for (var i = 0; i < count; i++)
            stock.Pieces.Add(new ProductPiece());

        db.ProductSizeStocks.Add(stock);
        await db.SaveChangesAsync();

        return stock.Pieces.Select(p => p.ProductPieceId).ToArray();
    }

    public async Task<int> CustomerAsync(decimal voucher = 0, int voucherDays = 60)
    {
        await using var db = Db();
        var customer = new Customer { FirstName = "Ana", LastName = "Prueba " + Guid.NewGuid().ToString("N") };

        if (voucher > 0)
        {
            customer.Vouchers.Add(new Voucher
            {
                OriginalAmount = voucher,
                RemainingAmount = voucher,
                ExpirationDate = StoreRules.FromDate(StoreRules.Today.AddDays(voucherDays)),
                Status = VoucherStatus.Active,
                SourceType = VoucherSourceType.Manual
            });
        }

        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        return customer.CustomerId;
    }

    public async Task<PieceStatus> StatusAsync(int pieceId)
    {
        await using var db = Db();

        return (await db.ProductPieces.SingleAsync(p => p.ProductPieceId == pieceId)).Status;
    }

    public async Task<int> StockAsync(int pieceId)
    {
        await using var db = Db();

        return await db.ProductPieces.Where(p => p.ProductPieceId == pieceId).Select(p => p.ProductSizeStock.Quantity).SingleAsync();
    }

    public async Task<decimal> BalanceAsync(int customerId)
    {
        await using var db = Db();

        return StoreRules.Balance(await db.Vouchers.Where(v => v.CustomerId == customerId).ToListAsync(), StoreRules.Today);
    }

    /// <summary>Ejecuta una accion como esa persona y regresa el resultado con su mensaje.</summary>
    public async Task<Reply> AsAsync<TController>(string username, Func<TController, Task<IActionResult>> action)
        where TController : StoreController
    {
        await using var db = Db();
        var controller = (TController)Activator.CreateInstance(typeof(TController), db, new StoreService(db, _limiter))!;
        var role = username == Admin ? Roles.Administrator : Roles.Cashier;
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.Role, role) }, "prueba"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = http };
        controller.TempData = new TempDataDictionary(http, new NoTempData());

        var result = await action(controller);

        return new Reply(result, controller.TempData["ErrorMessage"] as string, controller.TempData["SuccessMessage"] as string);
    }

    private sealed class NoTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}

public sealed record Reply(IActionResult Result, string? Error, string? Message)
{
    public Reply Ok()
    {
        Assert.Null(Error);
        Assert.IsNotType<NotFoundResult>(Result);

        return this;
    }

    public int Id => (int)Assert.IsType<RedirectToActionResult>(Result).RouteValues!["id"]!;
}

[CollectionDefinition(Name)]
public sealed class StoreCollection : ICollectionFixture<StoreDatabase>
{
    public const string Name = "base de datos";
}
