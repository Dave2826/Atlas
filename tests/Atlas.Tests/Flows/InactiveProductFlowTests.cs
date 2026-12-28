using Atlas.Controllers;
using Atlas.Models.Enums;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

// Un producto desactivado ya no se vende ni se aparta, aunque queden piezas
[Collection(StoreCollection.Name)]
public class InactiveProductFlowTests(StoreDatabase database)
{
    private async Task<(TestStore Store, int Piece, CustomerChoice Customer)> InactiveAsync()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(100))[0];
        var customer = new CustomerChoice { CustomerId = await store.CustomerAsync() };

        await using var db = store.Db();
        await db.Products.ExecuteUpdateAsync(p => p.SetProperty(x => x.IsActive, false));

        return (store, piece, customer);
    }

    [Fact]
    public async Task It_cannot_be_added_or_sold()
    {
        var (store, piece, _) = await InactiveAsync();

        var add = await store.AsAsync<SaleController>(Cashier, c => c.Add($"{piece}", null, null));
        var sale = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, new(), 0, 0, 0, 0, null, null));

        Assert.NotNull(add.Error);
        Assert.NotNull(sale.Error);
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(piece));
    }

    [Fact]
    public async Task It_cannot_be_put_on_layaway()
    {
        var (store, piece, customer) = await InactiveAsync();

        var add = await store.AsAsync<LayawayController>(Cashier, c => c.Add($"{piece}", null));
        var layaway = await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{piece}", customer, 0, PaymentMethod.Cash, null));

        Assert.NotNull(add.Error);
        Assert.NotNull(layaway.Error);
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(piece));
    }
}
