using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

public class CustomerController : StoreController
{
    public CustomerController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index() =>
        View(await Db.Customers.Include(c => c.Vouchers).Include(c => c.Layaways).Include(c => c.SpecialOrders)
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var customer = await Db.Customers
            .Include(c => c.Vouchers)
            .Include(c => c.Layaways)
            .Include(c => c.SpecialOrders)
            .Include(c => c.Sales)
            .FirstOrDefaultAsync(c => c.CustomerId == id);

        return customer == null ? NotFound() : View(customer);
    }

    // Alta y edicion en la misma pantalla. La tia decide quien es frecuente y lo anota en observaciones
    public async Task<IActionResult> Edit(int id = 0)
    {
        var customer = id == 0 ? new Customer() : await Db.Customers.FindAsync(id);

        return customer == null ? NotFound() : View(customer);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? firstName, string? lastName, string? phone, string? notes)
    {
        var customer = id == 0 ? new Customer() : await Db.Customers.FindAsync(id);

        if (customer == null)
            return NotFound();

        customer.FirstName = TextRules.Name(firstName) ?? string.Empty;
        customer.LastName = TextRules.Name(lastName) ?? string.Empty;
        customer.Phone = phone?.Trim();
        customer.Notes = TextRules.Sentence(notes);

        if (customer.FirstName.Length is 0 or > 150 || customer.LastName.Length is 0 or > 150 || customer.Phone?.Length > 50)
        {
            TempData["ErrorMessage"] = "Escribe nombre y apellido (el teléfono es opcional).";
            return View(customer);
        }

        if (id == 0)
            Db.Customers.Add(customer);

        await Db.SaveChangesAsync();

        return Done("Cliente guardado.", nameof(Details), new { id = customer.CustomerId });
    }
}
