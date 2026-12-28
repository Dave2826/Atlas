using Atlas.Controllers;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

// Etiquetas impresas por adelantado: el numero lo pone el trabajador y la talla la sabe el sistema
[Collection(StoreCollection.Name)]
public class LabelFlowTests(StoreDatabase database)
{
    // Un producto sin tallas definidas en su tipo: acepta cualquiera
    private static async Task<(TestStore Store, int Product)> NewAsync(StoreDatabase database)
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(100))[0];
        await using var db = store.Db();
        db.Sizes.AddRange(new Size { Name = "M", DisplayOrder = 1 }, new Size { Name = "XXG", DisplayOrder = 2 });
        await db.SaveChangesAsync();

        return (store, await db.ProductPieces.Where(p => p.ProductPieceId == piece)
            .Select(p => p.ProductSizeStock.ProductId).SingleAsync());
    }

    private static async Task<List<int>> PrintAsync(TestStore store, string size, int count)
    {
        (await store.AsAsync<LabelController>(Admin, c => c.Print(new() { [size] = count }))).Ok();
        await using var db = store.Db();

        return await db.PreprintedLabels.Where(l => l.Size == size).OrderBy(l => l.Number).Select(l => l.Number).ToListAsync();
    }

    private static Task<Reply> CaptureAsync(TestStore store, int product, string codes) =>
        store.AsAsync<ProductController>(Admin, c => c.AddStock(product, new() { new StockLine { Color = "Negro", Codes = codes } }));

    [Fact]
    public async Task The_size_comes_from_the_label_the_worker_used()
    {
        var (store, product) = await NewAsync(database);
        var medium = await PrintAsync(store, "M", 3);
        var large = await PrintAsync(store, "XXG", 2);

        (await CaptureAsync(store, product, $"{medium[2]}, JOB-{large[0]:D6} {medium[0]}")).Ok();

        await using var db = store.Db();
        var pieces = await db.ProductPieces.Where(p => p.ProductSizeStock.Color == "Negro")
            .OrderBy(p => p.ProductPieceId)
            .Select(p => new { p.ProductPieceId, p.ProductSizeStock.Size, p.ProductSizeStock.Quantity })
            .ToListAsync();
        Assert.Equal(new[] { medium[0], medium[2], large[0] }, pieces.Select(p => p.ProductPieceId));
        Assert.Equal(new[] { "M", "M", "XXG" }, pieces.Select(p => p.Size));
        Assert.Equal(new[] { 2, 2, 1 }, pieces.Select(p => p.Quantity));
    }

    [Fact]
    public async Task Printed_numbers_are_reserved()
    {
        var (store, _) = await NewAsync(database);
        var printed = await PrintAsync(store, "M", 5);

        var later = (await store.PiecesAsync(100))[0];

        Assert.Equal(5, printed.Count);
        Assert.True(later > printed.Max());
    }

    [Theory]
    [InlineData("999999")]
    [InlineData("{used}")]
    [InlineData("{free} {free}")]
    [InlineData("{free} hola")]
    public async Task A_wrong_code_saves_nothing(string text)
    {
        var (store, product) = await NewAsync(database);
        var numbers = await PrintAsync(store, "M", 2);
        (await CaptureAsync(store, product, $"{numbers[0]}")).Ok();

        var reply = await CaptureAsync(store, product,
            text.Replace("{used}", $"{numbers[0]}").Replace("{free}", $"{numbers[1]}"));

        Assert.NotNull(reply.Error);
        await using var db = store.Db();
        Assert.False(await db.ProductPieces.AnyAsync(p => p.ProductPieceId == numbers[1]));
    }

    [Fact]
    public async Task A_label_of_a_size_the_garment_does_not_have_is_refused()
    {
        var (store, product) = await NewAsync(database);
        var large = (await PrintAsync(store, "XXG", 1))[0];
        await using (var db = store.Db())
        {
            var type = await db.Products.Where(p => p.ProductId == product).Select(p => p.ProductTypeId).SingleAsync();
            var medium = await db.Sizes.SingleAsync(s => s.Name == "M");
            db.ProductTypeSizes.Add(new ProductTypeSize { ProductTypeId = type, SizeId = medium.SizeId });
            await db.SaveChangesAsync();
        }

        var reply = await CaptureAsync(store, product, $"{large}");

        Assert.Contains("XXG", reply.Error);
    }

    [Fact]
    public async Task Removing_a_mistyped_code_frees_the_label()
    {
        var (store, product) = await NewAsync(database);
        var number = (await PrintAsync(store, "M", 1))[0];
        (await CaptureAsync(store, product, $"{number}")).Ok();

        (await store.AsAsync<ProductController>(Admin, c => c.RemovePiece(product, $"{number}"))).Ok();
        var again = await CaptureAsync(store, product, $"{number}");

        again.Ok();
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(number));
        Assert.Equal(1, await store.StockAsync(number));
    }

    // Muchos tramos cortos de texto no deben volverse millones de numeros
    [Fact]
    public void Too_many_codes_at_once_are_refused()
    {
        Assert.Equal(600, StoreRules.Codes("1-200 201-400 401-600")!.Count);
        Assert.Null(StoreRules.Codes("1-200 201-400 401-600 601"));
        Assert.Null(StoreRules.Codes(string.Join(" ", Enumerable.Repeat("1-200", 100_000))));
    }

    [Theory]
    [InlineData("98, 101 110-112 JOB-000120", "98,101,110,111,112,120")]
    [InlineData("120 al 122, 7", "120,121,122,7")]
    [InlineData("", "")]
    [InlineData("98 rojo", null)]
    [InlineData("10-9999", null)]
    public void Codes_are_read_one_by_one_or_in_runs(string text, string? expected) =>
        Assert.Equal(expected, StoreRules.Codes(text) is { } codes ? string.Join(",", codes) : null);
}
