using Atlas.Models.Entities;

namespace Atlas.Models.ViewModels;

public record CustomerOption(int Id, string Name, decimal Balance);

// Cliente elegido de la lista, o los datos de uno nuevo
public class CustomerChoice
{
    public int? CustomerId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
}

public record DateRange(DateOnly From, DateOnly To)
{
    // Sin fechas, o con fechas al reves o absurdas, se usa algo razonable
    public static DateRange Of(DateOnly? from, DateOnly? to, DateOnly fallback)
    {
        var today = Atlas.Models.Shared.StoreRules.Today;
        var min = new DateOnly(2020, 1, 1);
        var end = to ?? (from == null ? today : from.Value);
        var start = from ?? (to == null ? fallback : end);

        if (end > today) end = today;
        if (end < min) end = min;
        if (start < min) start = min;
        if (start > end) start = end;

        return new DateRange(start, end);
    }
}

public record SoldRow(int SaleId, DateTime SoldAt, int? PieceId, string Product, string Size, string? Color,
    int Quantity, decimal Price, decimal? Cost, string Seller);

public record CashDay(decimal Cash, decimal Card, decimal Transfer, decimal Voucher, decimal Deposits, decimal Refunds);

public class CashModel
{
    public DateOnly Today { get; set; }
    public Atlas.Models.Entities.CashSession? Session { get; set; }
    public CashDay Money { get; set; } = null!;

    // Un dia anterior que sigue sin cerrar, y lo que debia haber (solo se calcula para el administrador)
    public Atlas.Models.Entities.CashSession? Pending { get; set; }
    public decimal PendingExpected { get; set; }
    public DateRange Range { get; set; } = null!;
    public List<Atlas.Models.Entities.CashSession> History { get; set; } = new();

    public decimal Out => Session?.Expenses.Sum(e => e.Amount) ?? 0;
    public decimal Expected => (Session?.OpeningAmount ?? 0) + Money.Cash + Money.Deposits - Money.Refunds - Out;
}

public class ExpenseModel
{
    public DateOnly Today { get; set; }
    public DateRange Range { get; set; } = null!;
    public List<Atlas.Models.Entities.Expense> Expenses { get; set; } = new();
}

public class ReportModel
{
    // Dias con la caja incompleta o que no cuadro
    public List<Atlas.Models.Entities.CashSession> CashProblems { get; set; } = new();
    public DateRange Range { get; set; } = null!;
    public List<SoldRow> Sold { get; set; } = new();
    public List<(Atlas.Models.Enums.PaymentMethod Method, decimal Sales, decimal Layaways, decimal Deposits)> Money { get; set; } = new();
    public List<Atlas.Models.Entities.Expense> Expenses { get; set; } = new();
    public decimal Refunded { get; set; }
    public List<decimal?> Defective { get; set; } = new();
}

public class ShiftModel
{
    public DateRange Range { get; set; } = null!;
    public List<Atlas.Models.Entities.Shift> Shifts { get; set; } = new();
}

public class RentModel
{
    public DateOnly Today { get; set; }
    public decimal Goal { get; set; }
    public decimal Saved { get; set; }
    public bool Example { get; set; }
    public List<Atlas.Models.Entities.RentSaving> Entries { get; set; } = new();
    public List<(DateOnly Month, decimal Saved, decimal Goal)> Past { get; set; } = new();

    public decimal Missing => Math.Max(0, Goal - Saved);
    public int Percent => (int)Math.Min(100, Math.Floor(Saved * 100 / Goal));
}

public class ExchangeModel
{
    public Atlas.Models.Entities.Sale Sale { get; set; } = null!;
    public Atlas.Models.Entities.SaleDetail Returned { get; set; } = null!;
    public List<Atlas.Models.Entities.ProductPiece> Pieces { get; set; } = new();
    public bool Late { get; set; }
}

public class PiecePickerModel
{
    public List<ProductPiece> Pieces { get; set; } = new();
    public string Controller { get; set; } = string.Empty;
    public int? OrderId { get; set; }
}

// Una prenda mala apartada y, si se habia vendido, su venta
public record DefectiveRow(Atlas.Models.Entities.ProductPiece Piece, Atlas.Models.Entities.SaleDetail? Sale);

public record LabelBatch(DateTime PrintedAt, int From, int To, int Free);

// Tallas, cuantas etiquetas sin usar hay de cada una y las ultimas impresiones
public record LabelsModel(List<string> Sizes, Dictionary<string, int> Free, List<LabelBatch> Batches);
