using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize]
public class ProductTypeController : Controller
{
    private readonly AtlasDbContext _context;

    public ProductTypeController(AtlasDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? searchTerm, string? statusFilter)
    {
        var query = _context.ProductTypes.Include(pt => pt.Department).AsQueryable();

        if (string.IsNullOrEmpty(statusFilter) || statusFilter == "Activos")
            query = query.Where(pt => pt.IsActive);
        else if (statusFilter == "Inactivos")
            query = query.Where(pt => !pt.IsActive);

        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(pt => EF.Functions.ILike(pt.Name, $"%{searchTerm}%"));

        query = query.OrderBy(pt => pt.DepartmentId).ThenBy(pt => pt.Name);

        var productTypes = await query.ToListAsync();

        ViewBag.TotalCount = await _context.ProductTypes.CountAsync();
        ViewBag.ActiveCount = await _context.ProductTypes.CountAsync(pt => pt.IsActive);
        ViewBag.InactiveCount = await _context.ProductTypes.CountAsync(pt => !pt.IsActive);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.StatusFilter = statusFilter ?? "Activos";

        return View(productTypes);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Create(ProductType productType)
    {
        productType.Name = TextRules.Sentence(productType.Name) ?? string.Empty;
        productType.Description = TextRules.Sentence(productType.Description);

        if (await _context.ProductTypes.AnyAsync(pt => EF.Functions.ILike(pt.Name, productType.Name)))
            ModelState.AddModelError("Name", "Ya existe un tipo de producto con ese nombre.");

        if (productType.DepartmentId != null && !await _context.Departments.AnyAsync(d => d.DepartmentId == productType.DepartmentId))
            ModelState.AddModelError("DepartmentId", "Ese departamento no existe.");

        if (ModelState.IsValid)
        {
            // Solo los campos del formulario: nada que venga colado en la peticion
            _context.Add(new ProductType
            {
                Name = productType.Name,
                Description = productType.Description,
                DepartmentId = productType.DepartmentId,
                IsActive = productType.IsActive
            });
            await _context.SaveChangesAsync();
            return RedirectToAction(Request.Form.ContainsKey("again") ? nameof(Create) : nameof(Index));
        }

        await LoadDepartmentsAsync();
        return View(productType);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var productType = await _context.ProductTypes.FirstOrDefaultAsync(pt => pt.ProductTypeId == id);

        if (productType == null)
            return NotFound();

        await LoadDepartmentsAsync();
        return View(productType);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var productType = await _context.ProductTypes.FindAsync(id);

        if (productType == null)
            return NotFound();

        await LoadDepartmentsAsync();
        return View(productType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int id, ProductType productType)
    {
        if (id != productType.ProductTypeId)
            return NotFound();

        productType.Name = TextRules.Sentence(productType.Name) ?? string.Empty;
        productType.Description = TextRules.Sentence(productType.Description);

        if (await _context.ProductTypes.AnyAsync(pt => EF.Functions.ILike(pt.Name, productType.Name) && pt.ProductTypeId != id))
            ModelState.AddModelError("Name", "Ya existe un tipo de producto con ese nombre.");

        if (productType.DepartmentId != null && !await _context.Departments.AnyAsync(d => d.DepartmentId == productType.DepartmentId))
            ModelState.AddModelError("DepartmentId", "Ese departamento no existe.");

        if (ModelState.IsValid)
        {
            try
            {
                var existing = await _context.ProductTypes.FindAsync(id);

                if (existing == null)
                    return NotFound();

                // Solo los campos del formulario: IsActive se conserva
                existing.Name = productType.Name;
                existing.Description = productType.Description;
                existing.DepartmentId = productType.DepartmentId;

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductTypeExists(productType.ProductTypeId))
                    return NotFound();

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        await LoadDepartmentsAsync();
        return View(productType);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var productType = await _context.ProductTypes.FirstOrDefaultAsync(pt => pt.ProductTypeId == id);

        if (productType == null)
            return NotFound();

        ViewBag.ProductCount = await _context.Products.CountAsync(p => p.ProductTypeId == id);

        await LoadDepartmentsAsync();
        return View(productType);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var productType = await _context.ProductTypes.FindAsync(id);

        if (productType != null)
        {
            productType.IsActive = false;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Activate(int id)
    {
        var productType = await _context.ProductTypes.FindAsync(id);

        if (productType != null)
        {
            productType.IsActive = true;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> ManageSizes(int id)
    {
        var productType = await _context.ProductTypes.FindAsync(id);

        if (productType == null)
            return NotFound();

        var allSizes = await _context.Sizes
            .Where(s => s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync();

        var associatedSizeIds = await _context.ProductTypeSizes
            .Where(pts => pts.ProductTypeId == id)
            .Select(pts => pts.SizeId)
            .ToListAsync();

        var viewModel = new ProductTypeSizeViewModel
        {
            ProductTypeId = productType.ProductTypeId,
            ProductTypeName = productType.Name,
            Sizes = allSizes.Select(s => new SizeCheckItem
            {
                SizeId = s.SizeId,
                Name = s.Name,
                DisplayOrder = s.DisplayOrder,
                IsSelected = associatedSizeIds.Contains(s.SizeId)
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> ManageSizes(int id, ProductTypeSizeViewModel model)
    {
        var productType = await _context.ProductTypes.FindAsync(id);

        if (productType == null)
            return NotFound();

        if (model.Sizes == null || !model.Sizes.Any(s => s.IsSelected))
        {
            var allSizes = await _context.Sizes
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.Name)
                .ToListAsync();

            model.ProductTypeName = productType.Name;
            model.Sizes = allSizes.Select(s => new SizeCheckItem
            {
                SizeId = s.SizeId,
                Name = s.Name,
                DisplayOrder = s.DisplayOrder,
                IsSelected = model.Sizes?.FirstOrDefault(m => m.SizeId == s.SizeId)?.IsSelected ?? false
            }).ToList();

            ModelState.AddModelError(string.Empty, "Debe seleccionar al menos una talla.");
            return View(model);
        }

        var existingRelations = await _context.ProductTypeSizes
            .Where(pts => pts.ProductTypeId == id)
            .ToListAsync();

        _context.ProductTypeSizes.RemoveRange(existingRelations);

        var selectedSizeIds = model.Sizes.Where(s => s.IsSelected).Select(s => s.SizeId);

        foreach (var sizeId in selectedSizeIds)
        {
            _context.ProductTypeSizes.Add(new ProductTypeSize
            {
                ProductTypeId = id,
                SizeId = sizeId
            });
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Tallas actualizadas correctamente.";
        return RedirectToAction(nameof(ManageSizes), new { id });
    }

    // Alta rapida desde el formulario de producto
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Quick(string? name, int? departmentId)
    {
        name = TextRules.Sentence(name) ?? string.Empty;

        if (name.Length is 0 or > 100)
            return BadRequest("Escribe un nombre de máximo 100 caracteres.");

        var item = await _context.ProductTypes.FirstOrDefaultAsync(x => x.Name.ToLower() == name.ToLower());

        if (item == null)
        {
            item = new ProductType
            {
                Name = name,
                DepartmentId = await _context.Departments.AnyAsync(d => d.DepartmentId == departmentId) ? departmentId : null
            };
            _context.ProductTypes.Add(item);
            await _context.SaveChangesAsync();
        }
        else if (!item.IsActive)
        {
            return BadRequest("Ya existe pero está inactivo. Actívalo en su catálogo.");
        }

        return Json(new { id = item.ProductTypeId, name = item.Name });
    }

    private async Task LoadDepartmentsAsync()
    {
        ViewBag.Departments = new SelectList(
            await _context.Departments.Where(d => d.IsActive).OrderBy(d => d.Name == "Accesorios").ThenBy(d => d.DepartmentId).ToListAsync(),
            "DepartmentId",
            "Name");
    }

    private bool ProductTypeExists(int id)
    {
        return _context.ProductTypes.Any(e => e.ProductTypeId == id);
    }
}
