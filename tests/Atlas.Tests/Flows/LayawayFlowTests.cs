using Atlas.Controllers;
using Atlas.Models.Enums;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

[Collection(StoreCollection.Name)]
public class LayawayFlowTests(StoreDatabase database)
{
    private async Task<(TestStore Store, int Piece, int Customer, int Layaway)> LayawayAsync(decimal deposit)
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(300))[0];
        var customer = await store.CustomerAsync();
        var created = await store.AsAsync<LayawayController>(Cashier,
            c => c.Create($"{piece}", new CustomerChoice { CustomerId = customer }, deposit, PaymentMethod.Cash, null));

        return (store, piece, customer, created.Ok().Id);
    }

    // La hojita que se cuelga en la prenda: 1, 2, 3... y despues del 100 vuelve a empezar
    [Fact]
    public async Task Each_layaway_gets_the_next_slip_number_and_starts_over_after_100()
    {
        var (store, _, customer, first) = await LayawayAsync(50);
        var choice = new CustomerChoice { CustomerId = customer };

        async Task<int> NextAsync()
        {
            var piece = (await store.PiecesAsync(300))[0];
            var id = (await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{piece}", choice, 0, PaymentMethod.Cash, null))).Ok().Id;
            await using var db = store.Db();
            return (await db.Layaways.SingleAsync(l => l.LayawayId == id)).SlipNumber;
        }

        var second = await NextAsync();
        await using (var db = store.Db())
            await db.Layaways.Where(l => l.LayawayId != first).ExecuteUpdateAsync(s => s.SetProperty(l => l.SlipNumber, 100));
        var afterHundred = await NextAsync();

        Assert.Equal(2, second);
        Assert.Equal(1, afterHundred);
    }

    [Fact]
    public async Task A_layaway_takes_the_piece_off_the_shelf()
    {
        var (store, piece, _, id) = await LayawayAsync(50);

        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
        await using var db = store.Db();
        Assert.Equal(50, await db.LayawayPayments.Where(p => p.LayawayId == id).SumAsync(p => p.Amount));
    }

    [Fact]
    public async Task A_reserved_piece_cannot_be_sold_or_reserved_again()
    {
        var (store, piece, customer, _) = await LayawayAsync(50);
        var choice = new CustomerChoice { CustomerId = customer };

        var sale = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 0, null, null));
        var layaway = await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{piece}", choice, 0, PaymentMethod.Cash, null));

        Assert.NotNull(sale.Error);
        Assert.NotNull(layaway.Error);
    }

    [Fact]
    public async Task It_is_delivered_only_when_fully_paid()
    {
        var (store, piece, _, id) = await LayawayAsync(100);

        var early = await store.AsAsync<LayawayController>(Cashier, c => c.Deliver(id));
        var tooMuch = await store.AsAsync<LayawayController>(Cashier, c => c.Pay(id, 201, PaymentMethod.Cash));
        (await store.AsAsync<LayawayController>(Cashier, c => c.Pay(id, 200, PaymentMethod.Card))).Ok();
        (await store.AsAsync<LayawayController>(Cashier, c => c.Deliver(id))).Ok();

        Assert.NotNull(early.Error);
        Assert.NotNull(tooMuch.Error);
        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
        await using var db = store.Db();
        Assert.Equal(LayawayStatus.Completed, (await db.Layaways.SingleAsync()).Status);
    }

    [Fact]
    public async Task A_worker_needs_the_admin_password_to_cancel()
    {
        var (store, piece, customer, id) = await LayawayAsync(80);

        var refused = await store.AsAsync<LayawayController>(Cashier, c => c.Cancel(id, "otra"));

        Assert.NotNull(refused.Error);
        Assert.Equal(PieceStatus.Reserved, await store.StatusAsync(piece));
        Assert.Equal(0, await store.BalanceAsync(customer));

        (await store.AsAsync<LayawayController>(Cashier, c => c.Cancel(id, AdminPassword))).Ok();

        Assert.Equal(PieceStatus.Available, await store.StatusAsync(piece));
        Assert.Equal(1, await store.StockAsync(piece));
        Assert.Equal(80, await store.BalanceAsync(customer));
    }

    [Fact]
    public async Task A_payment_can_come_from_the_voucher()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(300))[0];
        var customer = await store.CustomerAsync(voucher: 120);
        var choice = new CustomerChoice { CustomerId = customer };

        var id = (await store.AsAsync<LayawayController>(Cashier,
            c => c.Create($"{piece}", choice, 70, PaymentMethod.Voucher, null))).Ok().Id;
        var tooMuch = await store.AsAsync<LayawayController>(Cashier, c => c.Pay(id, 51, PaymentMethod.Voucher));

        Assert.NotNull(tooMuch.Error);
        Assert.Equal(50, await store.BalanceAsync(customer));
    }

    [Fact]
    public async Task A_delivered_layaway_shows_as_sold_without_counting_the_money_twice()
    {
        var (store, _, customer, id) = await LayawayAsync(100);
        (await store.AsAsync<LayawayController>(Cashier, c => c.Pay(id, 200, PaymentMethod.Cash))).Ok();

        (await store.AsAsync<LayawayController>(Cashier, c => c.Deliver(id))).Ok();

        await using var db = store.Db();
        var sale = await db.Sales.Include(s => s.SaleDetails).Include(s => s.SalePayments).SingleAsync();
        Assert.Equal(customer, sale.CustomerId);
        Assert.Equal(300, sale.TotalAmount);
        Assert.Equal(300, Assert.Single(sale.SaleDetails).Subtotal);
        Assert.Empty(sale.SalePayments);
    }

    [Fact]
    public async Task A_delivered_layaway_can_be_exchanged()
    {
        var (store, piece, customer, id) = await LayawayAsync(300);
        var other = (await store.PiecesAsync(100))[0];
        (await store.AsAsync<LayawayController>(Cashier, c => c.Deliver(id))).Ok();
        int sale, detail;
        await using (var db = store.Db())
        {
            var line = await db.SaleDetails.SingleAsync();
            (sale, detail) = (line.SaleId, line.SaleDetailId);
        }

        (await store.AsAsync<SaleController>(Cashier, c => c.ExchangeConfirmed(sale, detail, $"{other}",
            new CustomerChoice { CustomerId = customer }, 0, 0, 0, null, true, true, null))).Ok();

        Assert.Equal(200, await store.BalanceAsync(customer));
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(piece));
        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(other));
    }
}
