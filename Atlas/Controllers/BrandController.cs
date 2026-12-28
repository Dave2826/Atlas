using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize]
public class BrandController : Controller
{
    private readonly AtlasDbContext _context;

    public BrandController(AtlasDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? searchTerm, string? statusFilter)
    {
        var query = _context.Brands.AsQueryable();

        if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Activos")
            query = query.Where(b => b.IsActive);
        else if (statusFilter == "Inactivos")
            query = query.Where(b => !b.IsActive);

        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(b => EF.Functions.ILike(b.Name, $"%{searchTerm}%"));

        query = query.OrderBy(b => b.Name);

        var brands = await query.ToListAsync();

        ViewBag.TotalCount = await _context.Brands.CountAsync();
        ViewBag.ActiveCount = await _context.Brands.CountAsync(b => b.IsActive);
        ViewBag.InactiveCount = await _context.Brands.CountAsync(b => !b.IsActive);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.StatusFilter = statusFilter ?? "Activos";

        return View(brands);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Create(Brand brand)
    {
        brand.Name = TextRules.Name(brand.Name);

        if (await _context.Brands.AnyAsync(b => EF.Functions.ILike(b.Name, brand.Name)))
            ModelState.AddModelError("Name", "Ya existe una marca con ese nombre.");

        if (ModelState.IsValid)
        {
            // Solo los campos del formulario: nada que venga colado en la peticion
            _context.Add(new Brand { Name = brand.Name, Description = TextRules.Sentence(brand.Description), IsActive = brand.IsActive });
            await _context.SaveChangesAsync();
            return RedirectToAction(Request.Form.ContainsKey("again") ? nameof(Create) : nameof(Index));
        }

        return View(brand);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.BrandId == id);

        if (brand == null)
            return NotFound();

        return View(brand);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var brand = await _context.Brands.FindAsync(id);

        if (brand == null)
            return NotFound();

        return View(brand);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int id, Brand brand)
    {
        if (id != brand.BrandId)
            return NotFound();

        brand.Name = TextRules.Name(brand.Name);

        if (await _context.Brands.AnyAsync(b => EF.Functions.ILike(b.Name, brand.Name) && b.BrandId != id))
            ModelState.AddModelError("Name", "Ya existe una marca con ese nombre.");

        if (ModelState.IsValid)
        {
            try
            {
                var existing = await _context.Brands.FindAsync(id);

                if (existing == null)
                    return NotFound();

                // Solo los campos del formulario: IsActive se conserva
                existing.Name = brand.Name;
                existing.Description = TextRules.Sentence(brand.Description);

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BrandExists(brand.BrandId))
                    return NotFound();

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        return View(brand);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.BrandId == id);

        if (brand == null)
            return NotFound();

        return View(brand);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var brand = await _context.Brands.FindAsync(id);

        if (brand != null)
        {
            brand.IsActive = false;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Activate(int id)
    {
        var brand = await _context.Brands.FindAsync(id);

        if (brand != null)
        {
            brand.IsActive = true;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // Alta rapida desde el formulario de producto
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Quick(string? name)
    {
        name = TextRules.Name(name);

        if (name.Length is 0 or > 100)
            return BadRequest("Escribe un nombre de máximo 100 caracteres.");

        var item = await _context.Brands.FirstOrDefaultAsync(x => x.Name.ToLower() == name.ToLower());

        if (item == null)
        {
            item = new Brand { Name = name };
            _context.Brands.Add(item);
            await _context.SaveChangesAsync();
        }
        else if (!item.IsActive)
        {
            return BadRequest("Ya existe pero está inactivo. Actívalo en su catálogo.");
        }

        return Json(new { id = item.BrandId, name = item.Name });
    }

    private bool BrandExists(int id)
    {
        return _context.Brands.Any(e => e.BrandId == id);
    }
}
