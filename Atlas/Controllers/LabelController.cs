using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Atlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

// Etiquetas impresas por adelantado: se imprimen por talla y el trabajador decide cual pone en cada prenda
[Authorize(Roles = Roles.CatalogEditors)]
public class LabelController : StoreController
{
    private const int MaxPerPrint = 600;

    public LabelController(AtlasDbContext db, StoreService store) : base(db, store)
    {
    }

    public async Task<IActionResult> Index()
    {
        var labels = await Db.PreprintedLabels
            .Select(l => new { l.Number, l.Size, l.PrintedAt, Used = Db.ProductPieces.Any(p => p.ProductPieceId == l.Number) })
            .ToListAsync();

        return View(new LabelsModel(
            await SizesAsync(),
            labels.Where(l => !l.Used).GroupBy(l => l.Size).ToDictionary(g => g.Key, g => g.Count()),
            labels.GroupBy(l => l.PrintedAt).OrderByDescending(g => g.Key).Take(10)
                .Select(g => new LabelBatch(g.Key, g.Min(l => l.Number), g.Max(l => l.Number), g.Count(l => !l.Used)))
                .ToList()));
    }

    [HttpPost]
    public async Task<IActionResult> Print(Dictionary<string, int?> amounts)
    {
        var wanted = (await SizesAsync())
            .Select(size => (Size: size, Count: amounts.GetValueOrDefault(size) ?? 0))
            .Where(w => w.Count > 0)
            .ToList();
        var total = wanted.Sum(w => (long)w.Count);

        if (total == 0 || total > MaxPerPrint)
            return Back($"Escribe cuántas etiquetas de cada talla (máximo {MaxPerPrint} por vez).", nameof(Index));

        // La secuencia de las prendas avanza: esos numeros ya no se le dan a nadie mas
        var numbers = await Db.Database.SqlQueryRaw<int>(
            """
            SELECT nextval(pg_get_serial_sequence('"ProductPieces"', 'ProductPieceId'))::int AS "Value"
            FROM generate_series(1, {0})
            """, (int)total).ToListAsync();
        numbers.Sort();

        var printedAt = DateTime.UtcNow;
        var next = 0;

        foreach (var (size, count) in wanted)
            for (var i = 0; i < count; i++)
                Db.PreprintedLabels.Add(new PreprintedLabel { Number = numbers[next++], Size = size, PrintedAt = printedAt });

        Store.Log(User, "Etiquetas impresas", $"{LabelCode.Of(numbers[0])} a {LabelCode.Of(numbers[^1])}.");
        await Db.SaveChangesAsync();

        return RedirectToAction(nameof(Sheet), new { from = numbers[0], to = numbers[^1] });
    }

    // Solo las que aun no estan puestas en una prenda
    public async Task<IActionResult> Sheet(int from, int to) =>
        View(await Db.PreprintedLabels
            .Where(l => l.Number >= from && l.Number <= to && !Db.ProductPieces.Any(p => p.ProductPieceId == l.Number))
            .OrderBy(l => l.Number)
            .ToListAsync());

    // Como en la captura: sin tallas en el catalogo, Unitalla (ADR-003)
    private async Task<List<string>> SizesAsync()
    {
        var sizes = await Db.Sizes.Where(s => s.IsActive).OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name)
            .Select(s => s.Name).ToListAsync();

        return sizes.Count > 0 ? sizes : new() { "Unitalla" };
    }
}
