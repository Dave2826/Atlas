using Atlas.Controllers;
using Atlas.Models.Enums;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

// La prenda que llego para un pedido, con y sin dinero dejado
[Collection(StoreCollection.Name)]
public class OrderPieceFlowTests(StoreDatabase database)
{
    private async Task<(TestStore Store, int Piece, CustomerChoice Customer, int Order)> ArrivedAsync(decimal deposit)
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(300))[0];
        var customer = new CustomerChoice { CustomerId = await store.CustomerAsync() };
        var order = await OrderAsync(store, customer, piece, deposit);

        return (store, piece, customer, order);
    }

    private static async Task<int> OrderAsync(TestStore store, CustomerChoice customer, int piece, decimal deposit)
    {
        int type;
        await using (var db = store.Db())
            type = await db.ProductTypes.Select(t => t.ProductTypeId).FirstAsync();

        // Un anticipo en efectivo necesita la caja abierta
        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));
        var order = (await store.AsAsync<OrderController>(Cashier,
            c => c.Create(customer, type, new() { "4" }, new(), null, null, deposit))).Ok().Id;
        (await store.AsAsync<OrderController>(Cashier, c => c.Arrived(order, $"{piece}"))).Ok();

        return order;
    }

    [Fact]
    public async Task With_a_deposit_the_piece_is_kept_and_sold_to_that_customer()
    {
        var (store, piece, customer, order) = await ArrivedAsync(100);
        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));

        (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", order, customer, 0, 0, 0, 100, null, null))).Ok();

        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
        await using var db = store.Db();
        Assert.Equal(SpecialOrderStatus.Completed, (await db.SpecialOrders.SingleAsync()).Status);
    }

    [Fact]
    public async Task A_piece_already_sold_to_someone_else_cannot_be_sold_again_through_the_order()
    {
        var (store, piece, customer, order) = await ArrivedAsync(0);
        (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, new(), 0, 0, 0, 0, null, null))).Ok();

        var again = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", order, customer, 0, 0, 0, 0, null, null));

        Assert.NotNull(again.Error);
        await using var db = store.Db();
        Assert.Equal(1, await db.Sales.CountAsync());
    }

    [Fact]
    public async Task A_piece_on_someone_elses_layaway_cannot_be_sold_through_the_order()
    {
        var (store, piece, customer, order) = await ArrivedAsync(0);
        var other = new CustomerChoice { CustomerId = await store.CustomerAsync() };
        (await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{piece}", other, 50, PaymentMethod.Cash, null))).Ok();

        var sale = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", order, customer, 0, 0, 0, 0, null, null));

        Assert.NotNull(sale.Error);
        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));
    }

    [Fact]
    public async Task A_piece_kept_for_another_order_cannot_be_sold_through_this_one()
    {
        var (store, piece, customer, order) = await ArrivedAsync(0);
        var other = new CustomerChoice { CustomerId = await store.CustomerAsync() };
        await OrderAsync(store, other, piece, 100);

        var sale = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", order, customer, 0, 0, 0, 0, null, null));
        (await store.AsAsync<OrderController>(Admin, c => c.Cancel(order, null))).Ok();

        Assert.NotNull(sale.Error);
        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
    }

    [Fact]
    public async Task Cancelling_an_order_does_not_free_someone_elses_layaway()
    {
        var (store, piece, _, order) = await ArrivedAsync(0);
        var other = new CustomerChoice { CustomerId = await store.CustomerAsync() };
        (await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{piece}", other, 50, PaymentMethod.Cash, null))).Ok();

        (await store.AsAsync<OrderController>(Admin, c => c.Cancel(order, null))).Ok();

        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
    }
}
