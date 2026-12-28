using System.Globalization;
using System.Text;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

// Reporte de ventas, solo para el administrador y solo de lectura
[Authorize(Roles = Roles.Administrator)]
public class ReportController : Controller
{
    private readonly AtlasDbContext _context;

    private readonly Atlas.Services.StoreService _store;

    public ReportController(AtlasDbContext context, Atlas.Services.StoreService store)
    {
        _context = context;
        _store = store;
    }

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var range = DateRange.Of(from, to, StoreRules.Today);
        var start = StoreRules.StartUtc(range.From);
        var end = StoreRules.StartUtc(range.To.AddDays(1));

        var sold = await SoldAsync(start, end);
        var payments = await _context.SalePayments
            .Where(p => p.Sale.CreatedAt >= start && p.Sale.CreatedAt < end)
            .Select(p => new MoneyRow(p.PaymentMethod, p.Amount)).ToListAsync();
        var layaways = await _context.LayawayPayments
            .Where(p => p.CreatedAt >= start && p.CreatedAt < end)
            .Select(p => new MoneyRow(p.PaymentMethod, p.Amount)).ToListAsync();

        var cash = await _context.CashSessions.Include(c => c.User).Include(c => c.Expenses)
            .Where(c => c.Day >= range.From && c.Day <= range.To)
            .OrderByDescending(c => c.Day).ToListAsync();
        await _store.MarkAfterCloseAsync(cash);

        var deposits = await _context.Vouchers
            .Where(v => v.SourceType == VoucherSourceType.OrderDeposit && v.CreatedAt >= start && v.CreatedAt < end)
            .Select(v => new MoneyRow(v.DepositMethod ?? PaymentMethod.Cash, v.OriginalAmount)).ToListAsync();

        return View(new ReportModel
        {
            CashProblems = cash.Where(c => c.AfterClose != 0 || c.OpeningAmount < StoreRules.CashFund
                || c.LeftForChange < StoreRules.CashFund
                || (c.ClosedAt != null && c.ClosingAmount != c.ExpectedAmount)
                || (c.ClosedAt == null && c.Day < StoreRules.Today)).ToList(),
            Range = range,
            Sold = sold,
            // El vale y la prenda que regresa no son dinero que entra hoy
            Money = new[] { PaymentMethod.Cash, PaymentMethod.Card, PaymentMethod.Transfer }
                .Select(method => (method,
                    payments.Where(p => p.Method == method).Sum(p => p.Amount),
                    layaways.Where(p => p.Method == method).Sum(p => p.Amount),
                    deposits.Where(p => p.Method == method).Sum(p => p.Amount)))
                .ToList(),
            Expenses = await _context.Expenses
                .Where(x => x.CancelledAt == null && x.Day >= range.From && x.Day <= range.To)
                .ToListAsync(),
            // Lo que regreso porque salio malo: la tienda pierde su costo
            Defective = await _context.SaleDetails
                .Where(d => d.Defective && d.ProductPiece!.Status == PieceStatus.Removed
                    && d.ReturnedAt >= start && d.ReturnedAt < end)
                .Select(d => d.ProductSizeStock.Product.Cost)
                .ToListAsync(),
            Refunded = await _context.VoucherTransactions
                .Where(t => t.TransactionType == "Devolución de dinero" && t.CreatedAt >= start && t.CreatedAt < end)
                .SumAsync(t => t.Amount)
        });
    }

    // Una linea por prenda vendida, para abrirlo en Excel
    public async Task<IActionResult> Download(DateOnly? from, DateOnly? to)
    {
        var range = DateRange.Of(from, to, StoreRules.Today);
        var sold = await SoldAsync(StoreRules.StartUtc(range.From), StoreRules.StartUtc(range.To.AddDays(1)));
        var csv = new StringBuilder("Fecha,Hora,Venta,Código,Prenda,Talla,Color,Precio,Costo,Vendió\r\n");

        foreach (var row in sold.OrderBy(r => r.SoldAt))
        {
            csv.AppendJoin(',', new[]
            {
                StoreRules.ToStoreDate(row.SoldAt).ToString("yyyy-MM-dd"),
                StoreRules.Time(row.SoldAt),
                row.SaleId.ToString(),
                row.PieceId == null ? "" : LabelCode.Of(row.PieceId.Value),
                Cell(row.Product),
                Cell(row.Size),
                Cell(row.Color),
                row.Price.ToString(CultureInfo.InvariantCulture),
                row.Cost?.ToString(CultureInfo.InvariantCulture) ?? "",
                Cell(row.Seller)
            }).Append("\r\n");
        }

        // La marca inicial hace que Excel respete los acentos
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();

        return File(bytes, "text/csv", $"ventas-{range.From:yyyy-MM-dd}-a-{range.To:yyyy-MM-dd}.csv");
    }

    // Lo que se quedo el cliente: una prenda devuelta ya no cuenta como vendida
    private Task<List<SoldRow>> SoldAsync(DateTime start, DateTime end) =>
        _context.SaleDetails
            .Where(d => d.ReturnedAt == null && d.Sale.CreatedAt >= start && d.Sale.CreatedAt < end)
            .Select(d => new SoldRow(
                d.SaleId,
                d.Sale.CreatedAt,
                d.ProductPieceId,
                d.ProductSizeStock.Product.Name,
                d.ProductSizeStock.Size,
                d.ProductSizeStock.Color,
                d.Quantity,
                d.Subtotal,
                d.ProductSizeStock.Product.Cost,
                d.Sale.User.Username))
            .ToListAsync();

    // Comillas para las comas, y un apostrofo para que Excel no lo tome como formula
    private static string Cell(string? value)
    {
        var text = value ?? "";

        if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
            text = "'" + text;

        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    private record MoneyRow(PaymentMethod Method, decimal Amount);
}
