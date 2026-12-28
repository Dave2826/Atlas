using Atlas.Controllers;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

// El permiso temporal para que un trabajador de confianza de de alta productos
[Collection(StoreCollection.Name)]
public class ProductAccessFlowTests(StoreDatabase database)
{
    private static async Task<int> CashierIdAsync(TestStore store)
    {
        await using var db = store.Db();
        return await db.Users.Where(u => u.Username == Cashier).Select(u => u.UserId).SingleAsync();
    }

    private static async Task GrantAsync(TestStore store, int hours = 2) =>
        (await store.AsAsync<UserController>(Admin, async c => await c.Access(await CashierIdAsync(store), hours, null))).Ok();

    private static async Task<ProductFormViewModel> NewProductAsync(TestStore store)
    {
        await using var db = store.Db();
        var existing = await db.Products.FirstAsync();

        return new ProductFormViewModel
        {
            Name = "Blusa recién llegada", BrandId = existing.BrandId, ProductTypeId = existing.ProductTypeId, Cost = 100
        };
    }

    private static Task<Reply> CreateAsync(TestStore store, ProductFormViewModel model) =>
        store.AsAsync<ProductController>(Cashier, c => c.Create(model));

    private static Task<Reply> AddPiecesAsync(TestStore store, int productId) =>
        store.AsAsync<ProductController>(Cashier, c => c.AddStock(productId,
            new() { new StockLine { Color = "Negro", Amounts = new() { ["4"] = 2, ["Unitalla"] = 2 } } }));

    private static async Task<TestStore> StoreAsync(StoreDatabase database)
    {
        var store = await database.NewStoreAsync();
        await store.PiecesAsync(100);
        return store;
    }

    [Fact]
    public async Task Without_permission_a_cashier_cannot_create_products()
    {
        var store = await StoreAsync(database);

        var reply = await CreateAsync(store, await NewProductAsync(store));

        Assert.IsType<ForbidResult>(reply.Result);
    }

    [Fact]
    public async Task With_permission_the_cashier_creates_a_product_with_its_price()
    {
        var store = await StoreAsync(database);
        await GrantAsync(store);

        var id = (await CreateAsync(store, await NewProductAsync(store))).Ok().Id;

        await using var db = store.Db();
        var product = await db.Products.SingleAsync(p => p.ProductId == id);
        Assert.Equal(100, product.Cost);
        Assert.Equal(130, product.SalePrice);
        Assert.Equal(await CashierIdAsync(store), product.CreatedByUserId);
    }

    [Fact]
    public async Task The_permission_only_covers_pieces_of_products_the_cashier_created()
    {
        var store = await StoreAsync(database);
        await GrantAsync(store);
        var mine = (await CreateAsync(store, await NewProductAsync(store))).Ok().Id;
        int other;
        await using (var db = store.Db())
            other = await db.Products.Where(p => p.ProductId != mine).Select(p => p.ProductId).FirstAsync();

        Assert.IsNotType<ForbidResult>((await AddPiecesAsync(store, mine)).Result);
        Assert.IsType<ForbidResult>((await AddPiecesAsync(store, other)).Result);
    }

    [Fact]
    public async Task The_permission_stops_working_when_its_time_ends_or_the_admin_removes_it()
    {
        var store = await StoreAsync(database);
        var model = await NewProductAsync(store);
        await GrantAsync(store);
        var mine = (await CreateAsync(store, model)).Ok().Id;

        await using (var db = store.Db())
            await db.Users.Where(u => u.Username == Cashier)
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.ProductAccessUntil, DateTime.UtcNow.AddMinutes(-1)));

        Assert.IsType<ForbidResult>((await CreateAsync(store, model)).Result);
        Assert.IsType<ForbidResult>((await AddPiecesAsync(store, mine)).Result);

        await GrantAsync(store);
        var id = await CashierIdAsync(store);
        (await store.AsAsync<UserController>(Admin, c => c.RemoveAccess(id))).Ok();

        Assert.IsType<ForbidResult>((await CreateAsync(store, model)).Result);
    }

    // Con permiso solo se agrega: bajar o quitar existencias es de la encargada o el administrador
    [Fact]
    public async Task The_permission_never_lowers_or_removes_stock_and_additions_are_logged()
    {
        var store = await StoreAsync(database);
        await GrantAsync(store);
        var mine = (await CreateAsync(store, await NewProductAsync(store))).Ok().Id;
        await AddPiecesAsync(store, mine);
        int row;
        await using (var db = store.Db())
            row = await db.ProductSizeStocks.Where(s => s.ProductId == mine).Select(s => s.ProductSizeStockId).FirstAsync();

        var lower = await store.AsAsync<ProductController>(Cashier, c => c.SaveStock(mine, new() { [row] = 0 }));
        var remove = await store.AsAsync<ProductController>(Cashier, c => c.RemoveStock(mine, row));

        Assert.IsType<ForbidResult>(lower.Result);
        Assert.IsType<ForbidResult>(remove.Result);
        await using var after = store.Db();
        Assert.Equal(2, (await after.ProductSizeStocks.SingleAsync(s => s.ProductSizeStockId == row)).Quantity);
        Assert.Contains(await after.AuditEntries.ToListAsync(), a => a.Username == Cashier && a.Action == "Piezas con permiso de altas");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public async Task The_permission_needs_a_sensible_number_of_hours(int hours)
    {
        var store = await database.NewStoreAsync();
        var id = await CashierIdAsync(store);

        var reply = await store.AsAsync<UserController>(Admin, c => c.Access(id, hours, null));

        Assert.NotNull(reply.Error);
        await using var db = store.Db();
        Assert.Null((await db.Users.SingleAsync(u => u.UserId == id)).ProductAccessUntil);
    }
}
