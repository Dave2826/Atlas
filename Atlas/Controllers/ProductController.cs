using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize]
public class ProductController : Controller
{
    private const string OneSize = "Unitalla";
    private const int MaxQuantity = 100000;

    private readonly AtlasDbContext _context;

    private readonly StoreService _store;

    public ProductController(AtlasDbContext context, StoreService store)
    {
        _context = context;
        _store = store;
    }

    public async Task<IActionResult> Index(string statusFilter = "Activos", string? q = null)
    {
        var query = _context.Products
            .Include(p => p.Brand)
            .Include(p => p.ProductType)
            .Include(p => p.ProductSizeStocks)
                .ThenInclude(s => s.Pieces)
            .AsQueryable();

        if (statusFilter == "Activos")
            query = query.Where(p => p.IsActive);
        else if (statusFilter == "Inactivos")
            query = query.Where(p => !p.IsActive);

        ViewBag.StatusFilter = statusFilter;
        ViewBag.Query = q;
        ViewBag.Intake = await _store.ProductAccessAsync(User);

        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await FindWithDetailsAsync(id);

        if (product == null)
            return NotFound();

        ViewBag.MayCapture = await MayCaptureAsync(product);
        return View(product);
    }

    // Vista para imprimir etiquetas. "solo" (ids de prenda separados por coma) limita a lo recien agregado
    public async Task<IActionResult> Labels(int id, string? solo = null)
    {
        var product = await FindWithDetailsAsync(id);

        if (product == null)
            return NotFound();

        // Al cargarlas, EF las acomoda en su renglon
        await _context.ProductPieces.Where(p => p.ProductSizeStock.ProductId == id).LoadAsync();

        ViewBag.Only = (solo ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(v => int.TryParse(v, out var piece) ? piece : 0)
            .ToHashSet();
        ViewBag.SizeOrder = await AllSizesAsync();

        return View(product);
    }

    public async Task<IActionResult> Create(int brandId = 0, int productTypeId = 0)
    {
        if (!await MayCreateAsync())
            return Forbid();

        var model = new ProductFormViewModel { BrandId = brandId, ProductTypeId = productTypeId };
        await LoadSelectListsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model, List<StockLine>? lines = null)
    {
        if (!await MayCreateAsync())
            return Forbid();

        await ValidateCatalogsAsync(model);

        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync(model);
            return View(model);
        }

        var intake = User.CanEditCatalogs() ? null : await _store.ProductAccessAsync(User);
        var product = new Product { CreatedByUserId = intake?.UserId };
        Apply(model, product);

        // Quien tiene permiso temporal tambien pone costo y precio de lo que da de alta
        if (intake != null)
            ApplyPrices(model, product);

        var (added, created, error) = await PutPiecesAsync(product, new(), lines ?? new());

        if (error != null)
        {
            _context.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty, error);
            await LoadSelectListsAsync(model);
            return View(model);
        }

        _context.Products.Add(product);

        if (added.Count > 0 && !User.CanEditCatalogs())
            _store.Log(User, "Piezas con permiso de altas", $"{product.Name}: {string.Join(", ", added)}.");

        await _context.SaveChangesAsync();

        if (added.Count > 0)
        {
            TempData["SuccessMessage"] = "Agregado: " + string.Join(", ", added) + ".";
            TempData["Labels"] = string.Join(",", created);
        }

        // Despues de crear: imprimir etiquetas o capturar lo que falte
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
    [Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await FindWithDetailsAsync(id);

        return product == null ? NotFound() : View(product);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrator)]
    public Task<IActionResult> DeleteConfirmed(int id) => SetActiveAsync(id, false);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrator)]
    public Task<IActionResult> Activate(int id) => SetActiveAsync(id, true);

    public async Task<IActionResult> Stock(int id)
    {
        var product = await FindWithDetailsAsync(id);

        if (product == null)
            return NotFound();

        if (!await MayCaptureAsync(product))
            return Forbid();

        // Los colores que mas se han capturado van primero
        var used = await _context.ProductSizeStocks
            .GroupBy(s => s.Color)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(6)
            .ToListAsync();

        ViewBag.FreeLabels = await FreeLabelsAsync();

        return View(new ProductStockViewModel
        {
            Product = product,
            Rows = product.ProductSizeStocks.ToList(),
            Sizes = await AllSizesAsync(),
            Suggested = await _context.ProductTypeSizes
                .Where(t => t.ProductTypeId == product.ProductTypeId && t.Size.IsActive)
                .OrderBy(t => t.Size.DisplayOrder)
                .Select(t => t.Size.Name)
                .ToListAsync(),
            UsedColors = used
        });
    }

    // Varios colores, cada uno con sus tallas, en una sola captura. Si ya existe, la cantidad se suma
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStock(int id, List<StockLine> lines)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        if (!await MayCaptureAsync(product))
            return Forbid();

        var (added, created, error) = await PutPiecesAsync(product, await RowsWithPiecesAsync(id), lines);

        if (error != null)
            return Error(id, error);

        if (added.Count == 0)
            return Error(id, "Elige un color y escribe las etiquetas que pusiste.");

        if (!User.CanEditCatalogs())
            _store.Log(User, "Piezas con permiso de altas", $"{product.Name}: {string.Join(", ", added)}.");

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Agregado: " + string.Join(", ", added) + ".";
        TempData["Labels"] = string.Join(",", created);

        return RedirectToAction(nameof(Stock), new { id });
    }

    // Cada etiqueta capturada se vuelve una prenda; la talla la dice la etiqueta. No guarda: eso lo hace quien llama
    private async Task<(List<string> Added, List<int> Created, string? Error)> PutPiecesAsync(
        Product product, List<ProductSizeStock> rows, List<StockLine> lines)
    {
        var added = new List<string>();
        var created = new List<int>();
        var captured = new List<(string Color, List<int> Codes)>();
        var knownColors = await _context.ProductSizeStocks.Select(s => s.Color).Distinct().ToListAsync();

        foreach (var line in lines)
        {
            var color = TextRules.Sentence(line.Color);

            if (color == null || string.IsNullOrWhiteSpace(line.Codes))
                continue;

            if (color.Length > 50)
                return (added, created, "El color admite máximo 50 caracteres. No se guardó nada.");

            if (StoreRules.Codes(line.Codes) is not { } codes)
                return (added, created, $"No entendí las etiquetas en {color}. No se guardó nada.");

            // Se respeta como se escribio el color la primera vez
            color = knownColors.Concat(Colors.Common)
                .FirstOrDefault(c => string.Equals(c, color, StringComparison.OrdinalIgnoreCase)) ?? color;
            captured.Add((color, codes));

            if (captured.Sum(x => x.Codes.Count) > StoreRules.MaxCodes)
                return (added, created, $"Máximo {StoreRules.MaxCodes} etiquetas a la vez. No se guardó nada.");
        }

        var all = captured.SelectMany(c => c.Codes).ToList();

        if (all.Distinct().Count() != all.Count)
            return (added, created, "Hay una etiqueta repetida. No se guardó nada.");

        var labels = await _context.PreprintedLabels.Where(l => all.Contains(l.Number))
            .ToDictionaryAsync(l => l.Number, l => l.Size);
        var used = await _context.ProductPieces.Where(p => all.Contains(p.ProductPieceId))
            .Select(p => p.ProductPieceId).ToListAsync();
        var typeSizes = await _context.ProductTypeSizes
            .Where(t => t.ProductTypeId == product.ProductTypeId && t.Size.IsActive)
            .Select(t => t.Size.Name)
            .ToListAsync();

        foreach (var (color, codes) in captured)
        {
            foreach (var code in codes)
            {
                if (used.Contains(code))
                    return (added, created, $"La etiqueta {code} ya está en una prenda. No se guardó nada.");

                if (!labels.TryGetValue(code, out var size))
                    return (added, created, $"La etiqueta {code} no está impresa. No se guardó nada.");

                if (typeSizes.Count > 0 && !typeSizes.Contains(size))
                    return (added, created, $"La etiqueta {code} es talla {size} y esta prenda no la maneja. No se guardó nada.");

                var row = rows.FirstOrDefault(r => r.Size == size && r.Color == color);

                if (row == null)
                {
                    row = new ProductSizeStock
                    {
                        Product = product,
                        Size = size,
                        Color = color,
                        Status = ProductSizeStockStatus.Available
                    };
                    rows.Add(row);
                    _context.ProductSizeStocks.Add(row);
                }

                row.Quantity++;
                _context.ProductPieces.Add(new ProductPiece { ProductPieceId = code, ProductSizeStock = row });
                created.Add(code);
            }

            added.Add($"{codes.Count} en {color.ToLowerInvariant()}");
        }

        return (added, created, null);
    }

    // Para corregir una etiqueta mal escrita o una prenda que ya no esta
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePiece(int id, string? code)
    {
        // Quitar existencias no entra en el permiso temporal
        if (!User.CanEditCatalogs())
            return Forbid();

        var number = StoreRules.PieceId(code);
        var piece = await _context.ProductPieces.Include(p => p.ProductSizeStock)
            .FirstOrDefaultAsync(p => p.ProductPieceId == number && p.ProductSizeStock.ProductId == id);

        if (piece is not { Status: PieceStatus.Available })
            return Error(id, "Esa etiqueta no es de una prenda disponible de este producto.");

        var history = await _context.SaleDetails.AnyAsync(d => d.ProductPieceId == number)
            || await _context.LayawayItems.AnyAsync(i => i.ProductPieceId == number)
            || await _context.SpecialOrders.AnyAsync(o => o.ProductPieceId == number);

        // Sin historial la etiqueta queda libre para volver a usarse
        if (history)
            piece.Status = PieceStatus.Removed;
        else
            _context.ProductPieces.Remove(piece);

        piece.ProductSizeStock.Quantity--;
        _store.Log(User, "Prenda quitada", $"{LabelCode.Of(piece.ProductPieceId)} de {piece.ProductSizeStock.Color} {piece.ProductSizeStock.Size}.");
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Se quitó {LabelCode.Of(piece.ProductPieceId)}.";

        return RedirectToAction(nameof(Stock), new { id });
    }

    // Solo para corregir capturas: renglones en cero y sin ventas ni apartados
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveStock(int id, int stockId)
    {
        // Bajar o quitar existencias no entra en el permiso temporal
        if (!User.CanEditCatalogs())
            return Forbid();

        var row = await _context.ProductSizeStocks
            .FirstOrDefaultAsync(s => s.ProductSizeStockId == stockId && s.ProductId == id);

        if (row == null)
            return NotFound();

        if (row.Quantity != 0
            || await _context.SaleDetails.AnyAsync(d => d.ProductSizeStockId == stockId)
            || await _context.LayawayItems.AnyAsync(i => i.ProductSizeStockId == stockId)
            || await _context.ProductPieces.AnyAsync(p => p.ProductSizeStockId == stockId
                && (p.Status == PieceStatus.Reserved || p.Status == PieceStatus.Defective || p.WrittenOffAt != null)))
            return Error(id, "Solo se puede quitar un renglón en cero y sin ventas, apartados ni prendas malas.");

        _context.ProductPieces.RemoveRange(_context.ProductPieces.Where(p => p.ProductSizeStockId == stockId));
        _context.ProductSizeStocks.Remove(row);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Stock), new { id });
    }

    // Solo borra los productos de muestra (nombre terminado en "(ejemplo)") sin ventas ni apartados
    [Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> DeleteExamples()
    {
        return View(await Examples().OrderBy(p => p.Name).ToListAsync());
    }

    [HttpPost, ActionName("DeleteExamples")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> DeleteExamplesConfirmed()
    {
        var examples = await Examples().Include(p => p.ProductSizeStocks).ToListAsync();

        _context.ProductPieces.RemoveRange(_context.ProductPieces.Where(x => examples.Select(p => p.ProductId).Contains(x.ProductSizeStock.ProductId)));
        _context.ProductSizeStocks.RemoveRange(examples.SelectMany(p => p.ProductSizeStocks));
        _context.Products.RemoveRange(examples);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // La encargada y el administrador siempre; un trabajador solo mientras dure su permiso
    private async Task<bool> MayCreateAsync() =>
        User.CanEditCatalogs() || await _store.ProductAccessAsync(User) != null;

    private async Task<bool> MayCaptureAsync(Product product) =>
        User.CanEditCatalogs()
        || (await _store.ProductAccessAsync(User) is { } access && product.CreatedByUserId == access.UserId);

    private Task<List<ProductSizeStock>> RowsWithPiecesAsync(int productId) =>
        _context.ProductSizeStocks.Include(s => s.Pieces).Where(s => s.ProductId == productId).ToListAsync();

    // Una prenda (con su codigo) por cada pieza disponible. Si la cantidad baja se dan de baja
    // los codigos mas nuevos; el codigo nunca se reutiliza. Devuelve las prendas nuevas
    private IQueryable<Product> Examples() =>
        _context.Products.Where(p => EF.Functions.ILike(p.Name, "%(ejemplo)")
            && !p.ProductSizeStocks.Any(s =>
                _context.SaleDetails.Any(d => d.ProductSizeStockId == s.ProductSizeStockId)
                || _context.LayawayItems.Any(i => i.ProductSizeStockId == s.ProductSizeStockId)
                || s.Pieces.Any(x => x.Status == PieceStatus.Reserved || x.Status == PieceStatus.Defective
                    || x.WrittenOffAt != null)));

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
        product.Name = TextRules.Sentence(model.Name) ?? string.Empty;
        product.Description = TextRules.Sentence(model.Description);
        product.InternalCode = model.InternalCode;
        product.ImageUrl = model.ImageUrl;
        product.BrandId = model.BrandId;
        product.ProductTypeId = model.ProductTypeId;

        // Aunque alguien mande estos campos a mano, solo el administrador los cambia
        if (User.IsInRole(Roles.Administrator))
            ApplyPrices(model, product);
    }

    private static void ApplyPrices(ProductFormViewModel model, Product product)
    {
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

    // Todas las tallas activas. Si no hay ninguna, Unitalla (ADR-003)
    // Etiquetas impresas que aun no estan en una prenda: la pantalla dice la talla al escribirlas
    private Task<Dictionary<int, string>> FreeLabelsAsync() =>
        _context.PreprintedLabels
            .Where(l => !_context.ProductPieces.Any(p => p.ProductPieceId == l.Number))
            .ToDictionaryAsync(l => l.Number, l => l.Size);

    private async Task<List<string>> AllSizesAsync()
    {
        var sizes = await _context.Sizes
            .Where(s => s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => s.Name)
            .ToListAsync();

        return sizes.Count > 0 ? sizes : new List<string> { OneSize };
    }

    private async Task ValidateCatalogsAsync(ProductFormViewModel model, Product? current = null)
    {
        // Sin nombre se llama como la prenda
        if (string.IsNullOrWhiteSpace(model.Name))
            model.Name = await _context.ProductTypes.Where(t => t.ProductTypeId == model.ProductTypeId)
                .Select(t => t.Name).FirstOrDefaultAsync();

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
        ViewBag.CanPrice = User.IsInRole(Roles.Administrator)
            || (!User.CanEditCatalogs() && await _store.ProductAccessAsync(User) != null);

        ViewBag.Brands = new SelectList(
            await _context.Brands
                .Where(b => b.IsActive || b.BrandId == model.BrandId)
                .OrderByDescending(b => b.Name == "Sin marca")
                .ThenByDescending(b => _context.Products.Count(p => p.BrandId == b.BrandId))
                .ThenBy(b => b.Name)
                .ToListAsync(),
            "BrandId",
            "Name",
            model.BrandId);

        ViewBag.ProductTypes = await _context.ProductTypes
            .Where(t => t.IsActive || t.ProductTypeId == model.ProductTypeId)
            .OrderByDescending(t => _context.Products.Count(p => p.ProductTypeId == t.ProductTypeId))
            .ThenBy(t => t.Name)
            .ToListAsync();

        // Para capturar colores y cantidades en la misma pantalla del alta
        ViewBag.TypeSizes = (await _context.ProductTypeSizes
                .Where(t => t.Size.IsActive)
                .OrderBy(t => t.Size.DisplayOrder)
                .Select(t => new { t.ProductTypeId, t.Size.Name })
                .ToListAsync())
            .ToLookup(t => t.ProductTypeId, t => t.Name);
        ViewBag.FreeLabels = await FreeLabelsAsync();
        ViewBag.UsedColors = await _context.ProductSizeStocks.Select(s => s.Color).Distinct().ToListAsync();

        ViewBag.Departments = await _context.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name == "Accesorios").ThenBy(d => d.DepartmentId)
            .ToListAsync();
    }
}
