using System.Security.Claims;
using Atlas.Controllers;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

[Collection(StoreCollection.Name)]
public class SecurityFlowTests(StoreDatabase database)
{
    // Nadie puede meter un producto con precio al dar de alta una marca, talla o tipo
    [Fact]
    public async Task Catalog_forms_cannot_smuggle_products_or_links()
    {
        var store = await database.NewStoreAsync();
        await store.PiecesAsync(300);
        int typeId, brandId;
        await using (var db = store.Db())
        {
            typeId = await db.ProductTypes.Select(t => t.ProductTypeId).FirstAsync();
            brandId = await db.Brands.Select(b => b.BrandId).FirstAsync();
        }

        Product Smuggled() => new() { Name = "Colado", SalePrice = 1, BrandId = brandId, ProductTypeId = typeId };

        await using (var db = store.Db())
            await WithForm(new BrandController(db)).Create(new Brand { Name = "Trampa", Products = [Smuggled()] });
        await using (var db = store.Db())
            await WithForm(new ProductTypeController(db)).Create(new ProductType { Name = "Trampa", Products = [Smuggled()] });
        await using (var db = store.Db())
            await WithForm(new SizeController(db)).Create(new Size
            {
                Name = "Trampa",
                ProductTypeSizes = [new ProductTypeSize { ProductType = new ProductType { Name = "Colado", Products = [Smuggled()] } }]
            });

        await using var check = store.Db();
        Assert.False(await check.Products.AnyAsync(p => p.Name == "Colado"));
        Assert.True(await check.Brands.AnyAsync(b => b.Name == "Trampa"));
        Assert.True(await check.ProductTypes.AnyAsync(t => t.Name == "Trampa"));
        Assert.True(await check.Sizes.AnyAsync(s => s.Name == "Trampa"));
    }

    // Un vale es dinero: lo que "deja" el cliente tiene que estar en la caja al cerrar
    [Fact]
    public async Task A_voucher_typed_by_a_cashier_must_be_in_the_cash_drawer()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync();
        var who = new CustomerChoice { CustomerId = customer };

        var closedDrawer = await store.AsAsync<VoucherController>(Cashier, c => c.Create(who, 5000));
        Assert.NotNull(closedDrawer.Error);

        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        var byTransfer = await store.AsAsync<VoucherController>(Cashier, c => c.Create(who, 5000, PaymentMethod.Transfer));
        var fromBook = await store.AsAsync<VoucherController>(Cashier, c => c.Create(who, 5000, PaymentMethod.Cash, fromBook: true));
        Assert.NotNull(byTransfer.Error);
        Assert.NotNull(fromBook.Error);
        Assert.Equal(0, await store.BalanceAsync(customer));

        (await store.AsAsync<VoucherController>(Cashier, c => c.Create(who, 200))).Ok();
        (await store.AsAsync<CashController>(Cashier, c => c.Close(700, 500, null))).Ok();

        await using var db = store.Db();
        Assert.Equal(700, (await db.CashSessions.SingleAsync()).ExpectedAmount);
    }

    [Fact]
    public async Task Only_the_admin_copies_old_vouchers_and_they_do_not_touch_the_drawer()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync();
        var who = new CustomerChoice { CustomerId = customer };

        (await store.AsAsync<VoucherController>(Admin, c => c.Create(who, 300, PaymentMethod.Cash, fromBook: true))).Ok();
        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        (await store.AsAsync<CashController>(Cashier, c => c.Close(500, 500, null))).Ok();

        Assert.Equal(300, await store.BalanceAsync(customer));
        await using var db = store.Db();
        Assert.Equal(500, (await db.CashSessions.SingleAsync()).ExpectedAmount);
    }

    // Cerrar sesion invalida tambien las copias de la cookie
    [Fact]
    public async Task Signing_out_ends_every_copy_of_the_session()
    {
        var store = await database.NewStoreAsync();
        ClaimsPrincipal session;
        await using (var db = store.Db())
        {
            var user = await db.Users.Include(u => u.Role).SingleAsync(u => u.Username == Cashier);
            session = SessionValidator.CreatePrincipal(user, user.Role.Name);
        }

        await using (var db = store.Db())
        {
            Assert.True(await SessionValidator.IsCurrentAsync(db, session));
            await SessionValidator.EndSessionsAsync(db, session);
        }

        await using var after = store.Db();
        Assert.False(await SessionValidator.IsCurrentAsync(after, session));
    }

    // Vender con el vale de otra persona se permite (familias), pero queda anotado
    [Fact]
    public async Task Using_someone_elses_voucher_is_written_down()
    {
        var store = await database.NewStoreAsync();
        var piece = (await store.PiecesAsync(100))[0];
        var buyer = await store.CustomerAsync();
        var lender = await store.CustomerAsync(voucher: 100);

        (await store.AsAsync<SaleController>(Cashier, c => c.Create(piece.ToString(), null,
            new CustomerChoice { CustomerId = buyer }, 0, 0, 0, 100, null, null, [lender]))).Ok();

        await using var db = store.Db();
        Assert.True(await db.AuditEntries.AnyAsync(a => a.Action == "Vale de otro cliente"));
    }

    // El anticipo de un pedido tambien se vuelve vale: mismas reglas
    [Fact]
    public async Task An_order_deposit_typed_by_a_cashier_must_be_in_the_cash_drawer()
    {
        var store = await database.NewStoreAsync();
        var customer = await store.CustomerAsync();
        var who = new CustomerChoice { CustomerId = customer };
        await store.PiecesAsync(100);
        int type;
        await using (var db = store.Db())
            type = await db.ProductTypes.Select(t => t.ProductTypeId).FirstAsync();

        Task<Reply> Order(PaymentMethod method) => store.AsAsync<OrderController>(Cashier,
            c => c.Create(who, type, ["4"], [], null, null, 5000, method));

        var closedDrawer = await Order(PaymentMethod.Cash);
        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        var byTransfer = await Order(PaymentMethod.Transfer);
        Assert.NotNull(closedDrawer.Error);
        Assert.NotNull(byTransfer.Error);
        Assert.Equal(0, await store.BalanceAsync(customer));

        (await Order(PaymentMethod.Cash)).Ok();
        Assert.Equal(5000, await store.BalanceAsync(customer));
    }

    private static T WithForm<T>(T controller) where T : Controller
    {
        var http = new DefaultHttpContext();
        http.Request.ContentType = "application/x-www-form-urlencoded";
        http.Request.Form = new FormCollection(new());
        controller.ControllerContext = new ControllerContext { HttpContext = http };

        return controller;
    }
}
