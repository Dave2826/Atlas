using Atlas.Controllers;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

[Collection(StoreCollection.Name)]
public class CashFlowTests(StoreDatabase database)
{
    private static readonly CustomerChoice Nobody = new();

    [Fact]
    public async Task Cash_is_opened_only_once_a_day()
    {
        var store = await database.NewStoreAsync();

        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        var second = await store.AsAsync<CashController>(Cashier, c => c.Open(100, null));

        Assert.NotNull(second.Error);
        await using var db = store.Db();
        Assert.Equal(500, (await db.CashSessions.SingleAsync()).OpeningAmount);
    }

    [Fact]
    public async Task Expected_cash_counts_every_peso_that_went_in_or_out()
    {
        var store = await database.NewStoreAsync();
        var pieces = await store.PiecesAsync(200, 3);
        var customer = await store.CustomerAsync(voucher: 100);
        var choice = new CustomerChoice { CustomerId = customer };

        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));
        // Venta: 200 = 50 tarjeta + 30 transferencia + 120 efectivo
        (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{pieces[0]}", null, Nobody, 0, 50, 30, 0, null, null))).Ok();
        // Apartado con 60 de anticipo en efectivo
        (await store.AsAsync<LayawayController>(Cashier, c => c.Create($"{pieces[1]}", choice, 60, PaymentMethod.Cash, null))).Ok();
        // Anticipo de pedido en efectivo (40) y vale devuelto en dinero (25)
        await using (var db = store.Db())
        {
            var type = await db.ProductTypes.Select(t => t.ProductTypeId).FirstAsync();
            (await store.AsAsync<OrderController>(Cashier, c => c.Create(choice, type, new() { "4" }, new(), null, null, 40))).Ok();
        }
        (await store.AsAsync<VoucherController>(Admin, c => c.Refund(customer, 25, "Ya no vive aquí", null))).Ok();
        (await store.AsAsync<CashController>(Cashier, c => c.Spend(15, StoreRules.ExpenseCategories[0], null))).Ok();

        (await store.AsAsync<CashController>(Cashier, c => c.Close(680, 500, null))).Ok();

        await using var check = store.Db();
        var session = await check.CashSessions.SingleAsync();
        Assert.Equal(500 + 120 + 60 + 40 - 25 - 15, session.ExpectedAmount);
        Assert.Equal(680, session.ClosingAmount);
        Assert.Equal(Cashier, session.ClosedBy);
    }

    [Fact]
    public async Task Nothing_leaves_a_closed_cash_register()
    {
        var store = await database.NewStoreAsync();
        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));
        (await store.AsAsync<CashController>(Cashier, c => c.Close(500, 500, null))).Ok();

        var spend = await store.AsAsync<CashController>(Cashier, c => c.Spend(10, StoreRules.ExpenseCategories[0], null));
        var again = await store.AsAsync<CashController>(Cashier, c => c.Close(100, 100, null));

        Assert.NotNull(spend.Error);
        Assert.NotNull(again.Error);
        await using var db = store.Db();
        Assert.Empty(db.Expenses);
        Assert.Equal(500, (await db.CashSessions.SingleAsync()).ClosingAmount);
    }

    [Fact]
    public async Task Change_left_cannot_be_more_than_what_was_counted()
    {
        var store = await database.NewStoreAsync();
        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));

        var close = await store.AsAsync<CashController>(Cashier, c => c.Close(300, 500, null));

        Assert.NotNull(close.Error);
        await using var db = store.Db();
        Assert.Null((await db.CashSessions.SingleAsync()).ClosedAt);
    }

    [Fact]
    public async Task A_sale_after_closing_is_reported()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(150))[0];
        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));
        await store.AsAsync<CashController>(Cashier, c => c.Close(500, 500, null));

        await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, Nobody, 0, 0, 0, 0, null, null));
        var index = await store.AsAsync<CashController>(Admin, c => c.Index(null, null));

        var model = Assert.IsType<CashModel>(Assert.IsType<ViewResult>(index.Result).Model);
        Assert.Equal(150, model.Session!.AfterClose);
    }

    [Fact]
    public async Task Reopening_clears_the_closing_numbers()
    {
        var store = await database.NewStoreAsync();
        await store.AsAsync<CashController>(Cashier, c => c.Open(500, null));
        await store.AsAsync<CashController>(Cashier, c => c.Close(450, 450, null));

        (await store.AsAsync<CashController>(Admin, c => c.Reopen())).Ok();

        await using var db = store.Db();
        var session = await db.CashSessions.SingleAsync();
        Assert.Null(session.ClosedAt);
        Assert.Null(session.ExpectedAmount);
        Assert.Null(session.LeftForChange);
    }

    // Si nadie cerro un dia, se cierra despues con las cuentas de ese dia, no con las de hoy
    [Fact]
    public async Task A_day_left_open_can_be_closed_later()
    {
        var store = await database.NewStoreAsync();
        var yesterday = StoreRules.Today.AddDays(-1);
        await using (var db = store.Db())
        {
            var user = await db.Users.SingleAsync(u => u.Username == Cashier);
            db.CashSessions.Add(new CashSession { Day = yesterday, UserId = user.UserId, OpeningAmount = 500, OpenedAt = StoreRules.StartUtc(yesterday).AddHours(10) });
            await db.SaveChangesAsync();
        }

        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        var screen = await store.AsAsync<CashController>(Cashier, c => c.Index(null, null));
        Assert.Equal(yesterday, Assert.IsType<CashModel>(Assert.IsType<ViewResult>(screen.Result).Model).Pending!.Day);

        (await store.AsAsync<CashController>(Cashier, c => c.Close(480, 480, null, yesterday))).Ok();

        await using var after = store.Db();
        var closed = await after.CashSessions.SingleAsync(c => c.Day == yesterday);
        Assert.Equal(500, closed.ExpectedAmount);
        Assert.Equal(480, closed.ClosingAmount);
        Assert.NotNull(closed.ClosedAt);
        Assert.Null((await after.CashSessions.SingleAsync(c => c.Day == StoreRules.Today)).ClosedAt);
    }
}
