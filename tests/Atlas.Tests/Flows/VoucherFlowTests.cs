using Atlas.Controllers;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

[Collection(StoreCollection.Name)]
public class VoucherFlowTests(StoreDatabase database)
{
    [Fact]
    public async Task Leaving_more_money_renews_the_vouchers_still_valid()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync(voucher: 100, voucherDays: 3);

        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        (await store.AsAsync<VoucherController>(Cashier, c => c.Create(new CustomerChoice { CustomerId = customer }, 50))).Ok();

        await using var db = store.Db();
        var expires = await db.Vouchers.Select(v => v.ExpirationDate).Distinct().SingleAsync();
        Assert.Equal(StoreRules.Today.AddDays(StoreRules.VoucherDays), StoreRules.ToStoreDate(expires));
        Assert.Equal(150, await store.BalanceAsync(customer));
    }

    [Fact]
    public async Task Only_the_admin_can_give_money_back()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync(voucher: 100);

        var refused = await store.AsAsync<VoucherController>(Cashier, c => c.Refund(customer, 60, "Se muda", null));
        Assert.NotNull(refused.Error);
        Assert.Equal(100, await store.BalanceAsync(customer));

        (await store.AsAsync<VoucherController>(Cashier, c => c.Refund(customer, 60, "Se muda", AdminPassword))).Ok();
        var tooMuch = await store.AsAsync<VoucherController>(Admin, c => c.Refund(customer, 41, "Se muda", null));

        Assert.NotNull(tooMuch.Error);
        Assert.Equal(40, await store.BalanceAsync(customer));
    }

    [Fact]
    public async Task An_expired_voucher_can_be_brought_back()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync(voucher: 100, voucherDays: -5);
        int voucher;
        await using (var db = store.Db())
            voucher = (await db.Vouchers.SingleAsync()).VoucherId;

        Assert.Equal(0, await store.BalanceAsync(customer));
        (await store.AsAsync<VoucherController>(Admin, c => c.Extend(customer, voucher, 30, null))).Ok();

        Assert.Equal(100, await store.BalanceAsync(customer));
    }

    [Fact]
    public async Task A_sale_spends_the_voucher_and_the_rest_is_cash()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];
        var customer = await store.CustomerAsync(voucher: 100);
        var choice = new CustomerChoice { CustomerId = customer };

        var tooMuch = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 101, null, null));
        (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 100, null, null))).Ok();

        Assert.NotNull(tooMuch.Error);
        Assert.Equal(0, await store.BalanceAsync(customer));
        await using var db = store.Db();
        Assert.Equal(150, (await db.SalePayments.SingleAsync(p => p.PaymentMethod == PaymentMethod.Cash)).Amount);
        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(piece));
    }

    // Hijos o papas de confianza prestan su vale: se pueden juntar los de varios clientes
    [Fact]
    public async Task A_sale_can_use_the_vouchers_of_several_customers()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];
        var mother = await store.CustomerAsync(voucher: 100, voucherDays: 10);
        var son = await store.CustomerAsync(voucher: 80, voucherDays: 40);
        var choice = new CustomerChoice { CustomerId = mother };
        int[] both = [mother, son];

        var tooMuch = await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 181, null, null, both));
        (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 150, null, null, both))).Ok();

        Assert.NotNull(tooMuch.Error);
        Assert.Equal(0, await store.BalanceAsync(mother));
        Assert.Equal(30, await store.BalanceAsync(son));
        await using var db = store.Db();
        Assert.Equal(150, await db.SalePayments.Where(p => p.PaymentMethod == PaymentMethod.Voucher).SumAsync(p => p.Amount));
        Assert.Equal(mother, (await db.Sales.SingleAsync()).CustomerId);
    }

    // Si salio mala la tienda la absorbe: no regresa a la venta, pero el cliente si cambia o recibe vale
    [Fact]
    public async Task A_defective_garment_is_written_off_and_the_customer_is_still_covered()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];
        var customer = await store.CustomerAsync();
        var choice = new CustomerChoice { CustomerId = customer };
        var sale = (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 0, null, null))).Ok().Id;
        int detail;
        await using (var db = store.Db())
            detail = (await db.SaleDetails.SingleAsync()).SaleDetailId;

        var found = await store.AsAsync<SaleController>(Cashier, c => c.Changes($"{piece}"));
        // Dar de baja una prenda lo autoriza la encargada o el administrador
        var refused = await store.AsAsync<SaleController>(Cashier,
            c => c.ExchangeConfirmed(sale, detail, null, choice, 0, 0, 0, null, true, false, null, defective: true));
        Assert.NotNull(refused.Error);
        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(piece));

        // Una prenda mala no necesita tener bien el cierre y los botones
        (await store.AsAsync<SaleController>(Cashier,
            c => c.ExchangeConfirmed(sale, detail, null, choice, 0, 0, 0, null, true, false, AdminPassword, defective: true))).Ok();

        Assert.Equal(sale, found.Id);
        // Queda apartada: no se da de baja hasta que el administrador lo indique
        Assert.Equal(PieceStatus.Defective, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));
        Assert.Equal(250, await store.BalanceAsync(customer));
        await using (var check = store.Db())
            Assert.True((await check.SaleDetails.SingleAsync()).Defective);

        // El proveedor si la cambio: vuelve a exhibicion
        (await store.AsAsync<SaleController>(Admin, c => c.Resolve(piece, changed: true))).Ok();
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(piece));
        Assert.Equal(1, await store.StockAsync(piece));
    }

    // Se capturo, no se ha vendido y alguien le ve el defecto: se aparta, sin dinero de por medio
    [Theory]
    [InlineData(true, PieceStatus.Available, 1, 0)]
    [InlineData(false, PieceStatus.Removed, 0, 1)]
    public async Task A_garment_never_sold_can_be_set_aside(bool changed, PieceStatus end, int stock, int losses)
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];

        var refused = await store.AsAsync<SaleController>(Cashier, c => c.SetAside(piece, null));
        Assert.NotNull(refused.Error);
        (await store.AsAsync<SaleController>(Cashier, c => c.SetAside(piece, AdminPassword))).Ok();

        Assert.Equal(PieceStatus.Defective, await store.StatusAsync(piece));
        Assert.Equal(0, await store.StockAsync(piece));

        (await store.AsAsync<SaleController>(Admin, c => c.Resolve(piece, changed))).Ok();

        Assert.Equal(end, await store.StatusAsync(piece));
        Assert.Equal(stock, await store.StockAsync(piece));
        await using var db = store.Db();
        Assert.Equal(losses, await db.ProductPieces.CountAsync(p => p.WrittenOffAt != null));
        Assert.Empty(await db.Vouchers.ToListAsync());
    }

    // Quitar el renglon no puede borrar una prenda apartada ni el registro de una perdida
    [Fact]
    public async Task A_row_with_a_defective_garment_cannot_be_removed()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];
        (await store.AsAsync<SaleController>(Admin, c => c.SetAside(piece, null))).Ok();
        int product, row;
        await using (var db = store.Db())
        {
            var found = await db.ProductPieces.Include(p => p.ProductSizeStock).SingleAsync(p => p.ProductPieceId == piece);
            (product, row) = (found.ProductSizeStock.ProductId, found.ProductSizeStockId);
        }

        var waiting = await store.AsAsync<ProductController>(Admin, c => c.RemoveStock(product, row));
        (await store.AsAsync<SaleController>(Admin, c => c.Resolve(piece, false))).Ok();
        var writtenOff = await store.AsAsync<ProductController>(Admin, c => c.RemoveStock(product, row));

        Assert.NotNull(waiting.Error);
        Assert.NotNull(writtenOff.Error);
        Assert.Equal(PieceStatus.Removed, await store.StatusAsync(piece));
    }

    [Theory]
    [InlineData(true, PieceStatus.Sold, 0)]
    [InlineData(false, PieceStatus.Removed, 250)]
    public async Task A_customer_can_wait_for_the_supplier(bool changed, PieceStatus end, int voucher)
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(250))[0];
        var customer = await store.CustomerAsync();
        var choice = new CustomerChoice { CustomerId = customer };
        var sale = (await store.AsAsync<SaleController>(Cashier, c => c.Create($"{piece}", null, choice, 0, 0, 0, 0, null, null))).Ok().Id;
        int detail;
        await using (var db = store.Db())
            detail = (await db.SaleDetails.SingleAsync()).SaleDetailId;

        (await store.AsAsync<SaleController>(Cashier,
            c => c.ExchangeConfirmed(sale, detail, null, choice, 0, 0, 0, null, true, false, AdminPassword, defective: true, wait: true))).Ok();

        Assert.Equal(PieceStatus.Defective, await store.StatusAsync(piece));
        Assert.Equal(0, await store.BalanceAsync(customer));

        (await store.AsAsync<SaleController>(Admin, c => c.Resolve(piece, changed))).Ok();

        Assert.Equal(end, await store.StatusAsync(piece));
        Assert.Equal(voucher, await store.BalanceAsync(customer));
        Assert.Equal(0, await store.StockAsync(piece));
    }

    [Fact]
    public async Task A_cheaper_exchange_leaves_the_difference_on_the_voucher()
    {
        var store = await database.NewStoreAsync();
        var expensive = (await store.PiecesAsync(250))[0];
        var cheap = (await store.PiecesAsync(100))[0];
        var customer = await store.CustomerAsync();
        var choice = new CustomerChoice { CustomerId = customer };

        var sale = (await store.AsAsync<SaleController>(Cashier,
            c => c.Create($"{expensive}", null, choice, 0, 0, 0, 0, null, null))).Ok().Id;
        int detail;
        await using (var db = store.Db())
            detail = (await db.SaleDetails.SingleAsync()).SaleDetailId;

        (await store.AsAsync<SaleController>(Cashier,
            c => c.ExchangeConfirmed(sale, detail, $"{cheap}", choice, 0, 0, 0, null, true, true, null))).Ok();

        Assert.Equal(150, await store.BalanceAsync(customer));
        Assert.Equal(PieceStatus.Available, await store.StatusAsync(expensive));
        Assert.Equal(1, await store.StockAsync(expensive));
        Assert.Equal(PieceStatus.Sold, await store.StatusAsync(cheap));
    }
}
