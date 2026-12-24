using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize]
public class ProductController : Controller
{
    private const string OneSize = "Unitalla";
    private const string OneColor = "Único";
    private const int MaxQuantity = 100000;

    private readonly AtlasDbContext _context;

    public ProductController(AtlasDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string statusFilter = "Activos")
    {
        var query = _context.Products
            .Include(p => p.Brand)
            .Include(p => p.ProductType)
            .Include(p => p.ProductSizeStocks)
            .AsQueryable();

        if (statusFilter == "Activos")
            query = query.Where(p => p.IsActive);
        else if (statusFilter == "Inactivos")
            query = query.Where(p => !p.IsActive);

        ViewBag.StatusFilter = statusFilter;

        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await FindWithDetailsAsync(id);

        return product == null ? NotFound() : View(product);
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Create(int brandId = 0, int productTypeId = 0)
    {
        var model = new ProductFormViewModel { BrandId = brandId, ProductTypeId = productTypeId };
        await LoadSelectListsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        await ValidateCatalogsAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync(model);
            return View(model);
        }

        var product = new Product();
        Apply(model, product);

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Despues de crear, capturar existencias
        return RedirectToAction(nameof(Stock), new { id = product.ProductId });
    }

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var model = new ProductFormViewModel
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Description = product.Description,
            InternalCode = product.InternalCode,
            ImageUrl = product.ImageUrl,
            BrandId = product.BrandId,
            ProductTypeId = product.ProductTypeId,
            Cost = isAdmin ? product.Cost : null,
            SalePrice = isAdmin ? product.SalePrice : null
        };

        await LoadSelectListsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        await ValidateCatalogsAsync(model, product);

        if (!ModelState.IsValid)
        {
            model.ProductId = id;
            await LoadSelectListsAsync(model);
            return View(model);
        }

        Apply(model, product);
        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Los productos no se borran: se desactivan para conservar el historial
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await FindWithDetailsAsync(id);

        return product == null ? NotFound() : View(product);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public Task<IActionResult> DeleteConfirmed(int id) => SetActiveAsync(id, false);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public Task<IActionResult> Activate(int id) => SetActiveAsync(id, true);

    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> Stock(int id)
    {
        var product = await FindWithDetailsAsync(id);

        if (product == null)
            return NotFound();

        var sizes = await SizesForAsync(product.ProductTypeId);

        // Los colores que mas se han capturado van primero
        var used = await _context.ProductSizeStocks
            .GroupBy(s => s.Color)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(6)
            .ToListAsync();

        return View(new ProductStockViewModel
        {
            Product = product,
            Rows = product.ProductSizeStocks.ToList(),
            Sizes = sizes,
            UsedColors = used,
            TypeHasSizes = await _context.ProductTypeSizes.AnyAsync(t => t.ProductTypeId == product.ProductTypeId)
        });
    }

    // Un color y varias tallas en una sola captura. Si ya existe, la cantidad se suma
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> AddStock(int id, string? color, string? otherColor, Dictionary<string, int?> amounts)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        var chosen = string.IsNullOrWhiteSpace(otherColor) ? color : otherColor;
        chosen = chosen?.Trim();

        if (string.IsNullOrEmpty(chosen))
            return Error(id, "Elige un color.");

        if (chosen.Length > 50)
            return Error(id, "El color admite máximo 50 caracteres.");

        var toAdd = amounts.Where(a => a.Value is not null and not 0).ToList();

        if (toAdd.Count == 0)
            return Error(id, "Escribe la cantidad en al menos una talla.");

        var sizes = await SizesForAsync(product.ProductTypeId);

        if (toAdd.Any(a => !sizes.Contains(a.Key) || a.Value is < 0 or > MaxQuantity))
            return Error(id, "Revisa las cantidades. No se guardó nada.");

        // Se respeta como se escribio el color la primera vez
        var existingName = await _context.ProductSizeStocks
            .Where(s => s.Color.ToLower() == chosen.ToLower())
            .Select(s => s.Color)
            .FirstOrDefaultAsync();
        chosen = existingName
            ?? Colors.Common.FirstOrDefault(c => string.Equals(c, chosen, StringComparison.OrdinalIgnoreCase))
            ?? chosen;

        var rows = await _context.ProductSizeStocks
            .Where(s => s.ProductId == id && s.Color == chosen)
            .ToListAsync();

        foreach (var (size, amount) in toAdd)
        {
            var row = rows.FirstOrDefault(r => r.Size == size);

            if (row == null)
            {
                _context.ProductSizeStocks.Add(new ProductSizeStock
                {
                    ProductId = id,
                    Size = size,
                    Color = chosen,
                    Quantity = amount!.Value,
                    Status = ProductSizeStockStatus.Available
                });
            }
            else
            {
                row.Quantity += amount!.Value;
            }
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Agregado: {chosen}, {toAdd.Sum(a => a.Value)} piezas.";

        return RedirectToAction(nameof(Stock), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> SaveStock(int id, Dictionary<int, int?> quantities)
    {
        var rows = await _context.ProductSizeStocks.Where(s => s.ProductId == id).ToListAsync();

        foreach (var row in rows)
        {
            if (!quantities.TryGetValue(row.ProductSizeStockId, out var quantity))
                continue;

            if (quantity is null or < 0 or > MaxQuantity)
                return Error(id, $"Cantidad no válida en {row.Size} {row.Color}. No se guardó nada.");

            row.Quantity = quantity.Value;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Existencias guardadas.";

        return RedirectToAction(nameof(Stock), new { id });
    }

    // Solo para corregir capturas: renglones en cero y sin ventas ni apartados
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.CatalogEditors)]
    public async Task<IActionResult> RemoveStock(int id, int stockId)
    {
        var row = await _context.ProductSizeStocks
            .FirstOrDefaultAsync(s => s.ProductSizeStockId == stockId && s.ProductId == id);

        if (row == null)
            return NotFound();

        if (row.Quantity != 0
            || await _context.SaleDetails.AnyAsync(d => d.ProductSizeStockId == stockId)
            || await _context.LayawayItems.AnyAsync(i => i.ProductSizeStockId == stockId))
            return Error(id, "Solo se puede quitar un renglón en cero y sin ventas ni apartados.");

        _context.ProductSizeStocks.Remove(row);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Stock), new { id });
    }

    private IActionResult Error(int id, string message)
    {
        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Stock), new { id });
    }

    private async Task<IActionResult> SetActiveAsync(int id, bool active)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        product.IsActive = active;
        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private void Apply(ProductFormViewModel model, Product product)
    {
        product.Name = model.Name.Trim();
        product.Description = model.Description;
        product.InternalCode = model.InternalCode;
        product.ImageUrl = model.ImageUrl;
        product.BrandId = model.BrandId;
        product.ProductTypeId = model.ProductTypeId;

        // Aunque alguien mande estos campos a mano, solo el administrador los cambia
        if (!User.IsInRole(Roles.Administrator))
            return;

        product.Cost = model.Cost;
        product.SalePrice = model.SalePrice
            ?? (model.Cost is null ? null : Pricing.Suggest(model.Cost.Value));
    }

    private Task<Product?> FindWithDetailsAsync(int id) =>
        _context.Products
            .Include(p => p.Brand)
            .Include(p => p.ProductType)
            .Include(p => p.ProductSizeStocks)
            .FirstOrDefaultAsync(p => p.ProductId == id);

    private async Task<List<string>> SizesForAsync(int productTypeId)
    {
        var sizes = await _context.ProductTypeSizes
            .Where(pts => pts.ProductTypeId == productTypeId && pts.Size.IsActive)
            .OrderBy(pts => pts.Size.DisplayOrder)
            .Select(pts => pts.Size.Name)
            .ToListAsync();

        // ADR-003: lo que no tiene tallas usa Unitalla
        return sizes.Count > 0 ? sizes : new List<string> { OneSize };
    }

    private async Task ValidateCatalogsAsync(ProductFormViewModel model, Product? current = null)
    {
        if (!await _context.Brands.AnyAsync(b => b.BrandId == model.BrandId
                && (b.IsActive || (current != null && current.BrandId == b.BrandId))))
            ModelState.AddModelError(nameof(model.BrandId), "Selecciona una marca.");

        if (!await _context.ProductTypes.AnyAsync(t => t.ProductTypeId == model.ProductTypeId
                && (t.IsActive || (current != null && current.ProductTypeId == t.ProductTypeId))))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Selecciona un tipo de producto.");
    }

    // Catalogos activos, mas el que el producto ya tiene
    private async Task LoadSelectListsAsync(ProductFormViewModel model)
    {
        ViewBag.Brands = new SelectList(
            await _context.Brands
                .Where(b => b.IsActive || b.BrandId == model.BrandId)
                .OrderBy(b => b.Name)
                .ToListAsync(),
            "BrandId",
            "Name",
            model.BrandId);

        ViewBag.ProductTypes = new SelectList(
            await _context.ProductTypes
                .Where(t => t.IsActive || t.ProductTypeId == model.ProductTypeId)
                .OrderBy(t => t.Name)
                .ToListAsync(),
            "ProductTypeId",
            "Name",
            model.ProductTypeId);
    }
}
