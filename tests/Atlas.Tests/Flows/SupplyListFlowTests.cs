using Atlas.Controllers;
using Atlas.Models.Entities;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static Atlas.Tests.Flows.TestStore;

namespace Atlas.Tests.Flows;

// La lista para surtir va por prenda, con bebe aparte, y en cada una primero quien ya dejo dinero
[Collection(StoreCollection.Name)]
public class SupplyListFlowTests(StoreDatabase database)
{
    [Fact]
    public async Task It_is_sorted_by_garment_with_baby_apart_and_paid_orders_first()
    {
        var store = await database.NewStoreAsync();
        var customer = new CustomerChoice { CustomerId = await store.CustomerAsync() };

        int womenPants, menJogger, menPants, babyBlanket;
        await using (var db = store.Db())
        {
            var men = new Department { Name = "Hombre de prueba" };
            var women = new Department { Name = "Mujer de prueba" };
            db.Add(men);
            await db.SaveChangesAsync();
            db.Add(women);
            var baby = new Department { Name = "Bebé" };
            db.Add(baby);
            await db.SaveChangesAsync();

            var types = new[]
            {
                new ProductType { Name = "Pantalón dama", Department = women },
                new ProductType { Name = "Pantalón de vestir", Department = men },
                new ProductType { Name = "Jogger", Department = men },
                new ProductType { Name = "Cobertor", Department = baby }
            };
            db.AddRange(types);
            await db.SaveChangesAsync();
            (womenPants, menPants, menJogger, babyBlanket) =
                (types[0].ProductTypeId, types[1].ProductTypeId, types[2].ProductTypeId, types[3].ProductTypeId);
        }

        (await store.AsAsync<CashController>(Cashier, c => c.Open(500, null))).Ok();
        async Task<int> Ask(int type, decimal deposit) => (await store.AsAsync<OrderController>(Cashier,
            c => c.Create(customer, type, new() { "32" }, new(), null, null, deposit))).Ok().Id;

        var blanket = await Ask(babyBlanket, 0);
        var dama = await Ask(womenPants, 0);
        var vestir = await Ask(menPants, 0);
        var jogger = await Ask(menJogger, 0);
        var vestirPaid = await Ask(menPants, 50);

        var result = (ViewResult)(await store.AsAsync<OrderController>(Cashier, c => c.Supply())).Result;

        var listed = Assert.IsType<List<SpecialOrder>>(result.Model);
        Assert.Equal(new[] { jogger, dama, vestirPaid, vestir, blanket }, listed.Select(o => o.SpecialOrderId));
        var paid = Assert.IsType<HashSet<int>>(result.ViewData["Paid"]);
        Assert.Equal(new[] { vestirPaid }, paid);
    }
}
