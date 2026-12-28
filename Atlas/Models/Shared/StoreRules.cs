using System.Globalization;
using Atlas.Models.Entities;
using Atlas.Models.Enums;

namespace Atlas.Models.Shared;

/// <summary>Reglas de la tienda para apartados, vales y pedidos.</summary>
public static class StoreRules
{
    public const int VoucherDays = 60;
    public const int ExchangeDays = 14;

    /// <summary>Ultimo dia en que un trabajador puede cambiar lo vendido en esa fecha.</summary>
    public static DateOnly ExchangeUntil(DateOnly sold) => sold.AddDays(ExchangeDays);

    /// <summary>"1 prenda", "2 prendas".</summary>
    public static string Count(int number, string one, string many) => $"{number} {(number == 1 ? one : many)}";

    // Con estas piezas o menos, un producto se avisa para el surtido
    public const int LowStock = 2;

    // Mercancia se anota aparte: su costo ya se descuenta en cada venta
    public const string Merchandise = "Mercancía";

    public static readonly string[] ExpenseCategories =
        { "Comida", "Gasolina", "Casetas", "Luz", "Internet", "Renta", Merchandise, "Otros" };

    // Fondo de cambio con el que se abre la caja cada dia
    public const decimal CashFund = 500m;

    /// <summary>Cuanto falta para completar el fondo de cambio.</summary>
    public static decimal FundShort(decimal amount) => Math.Max(0, CashFund - amount);

    // Ejemplo de renta de un local pequeno en CDMX; el administrador pone la real
    public const decimal ExampleRent = 7000m;

    /// <summary>Cuanto guardar al dia, contando hoy, para llegar a fin de mes.</summary>
    public static decimal PerDay(decimal missing, DateOnly today) =>
        missing <= 0 ? 0 : Math.Ceiling(missing / (DateTime.DaysInMonth(today.Year, today.Month) - today.Day + 1));

    public const decimal RecommendedDeposit = 50m;
    // Las hojitas de apartado van del 1 al 100 y vuelven a empezar
    public const int LastSlip = 100;

    public static int NextSlip(int previous) => previous % LastSlip + 1;

    public const int MaxAttempts = 3;

    // La tienda esta en CDMX; el servidor puede estar en otra hora
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");

    public static DateOnly Today => ToStoreDate(DateTime.UtcNow);

    public static DateOnly ToStoreDate(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone));

    /// <summary>A que hora UTC empieza ese dia en la tienda.</summary>
    public static DateTime StartUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), Zone);

    public static string Time(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone)
            .ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();

    // Las fechas limite se guardan al mediodia UTC para que no cambien de dia al convertirlas
    public static DateTime FromDate(DateOnly date) => date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);

    /// <summary>Un mes; 15 dias si se aparta del 15 de diciembre al 6 de enero.</summary>
    public static DateOnly LayawayExpiry(DateOnly from) =>
        (from.Month == 12 && from.Day >= 15) || (from.Month == 1 && from.Day <= 6)
            ? from.AddDays(15)
            : from.AddMonths(1);

    /// <summary>Aviso para cerrar la caja: 10 minutos antes de las 8 pm, hora de la tienda.</summary>
    public static DateTime ClosingReminderUtc(DateOnly day) => StartUtc(day).AddHours(19).AddMinutes(50);

    public static DateOnly NextSaturday(DateOnly from)
    {
        var days = ((int)DayOfWeek.Saturday - (int)from.DayOfWeek + 7) % 7;
        return from.AddDays(days == 0 ? 7 : days);
    }

    public static bool IsUsable(Voucher voucher, DateOnly today) =>
        voucher.Status is VoucherStatus.Active or VoucherStatus.PartiallyUsed
        && voucher.RemainingAmount > 0
        && ToStoreDate(voucher.ExpirationDate) >= today;

    public static decimal Balance(IEnumerable<Voucher> vouchers, DateOnly today) =>
        vouchers.Where(v => IsUsable(v, today)).Sum(v => v.RemainingAmount);

    /// <summary>Gasta primero el vale que vence antes. Si no alcanza no cambia nada y devuelve null.</summary>
    public static List<(Voucher Voucher, decimal Amount)>? Spend(IEnumerable<Voucher> vouchers, decimal amount, DateOnly today)
    {
        var usable = vouchers.Where(v => IsUsable(v, today)).OrderBy(v => v.ExpirationDate).ThenBy(v => v.VoucherId).ToList();

        if (amount <= 0 || usable.Sum(v => v.RemainingAmount) < amount)
            return null;

        var spent = new List<(Voucher, decimal)>();

        foreach (var voucher in usable)
        {
            if (amount == 0)
                break;

            var part = Math.Min(amount, voucher.RemainingAmount);
            voucher.RemainingAmount -= part;
            voucher.Status = voucher.RemainingAmount == 0 ? VoucherStatus.Consumed : VoucherStatus.PartiallyUsed;
            amount -= part;
            spent.Add((voucher, part));
        }

        return spent;
    }

    public static string Money(decimal amount) => "$" + amount.ToString("#,##0.##", CultureInfo.InvariantCulture);

    public static string Date(DateTime value) => ToStoreDate(value).ToString("d MMM yyyy", CultureInfo.GetCultureInfo("es-MX"));

    public static string Date(DateOnly value) => value.ToString("ddd d MMM", CultureInfo.GetCultureInfo("es-MX"));

    /// <summary>Acepta "254", "JOB-000254" o "job000254".</summary>
    public static int? PieceId(string? code)
    {
        var text = (code ?? string.Empty).Trim().ToUpperInvariant();

        if (text.StartsWith("JOB"))
            text = text[3..].TrimStart('-', ' ');

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }

    public const int MaxCodes = 600;

    /// <summary>"98, 101 110-112" o "120 al 122". Regresa null si algo no es un codigo o son demasiados.</summary>
    public static List<int>? Codes(string? text)
    {
        // El texto se limita antes de leerlo: 600 codigos nunca ocupan tanto
        if (text?.Length > 10 * MaxCodes)
            return null;

        var joined = System.Text.RegularExpressions.Regex.Replace(text ?? string.Empty, @"(\d)\s*(?:-|\bal\b|\ba\b|\bhasta\b)\s*(?=\d)", "$1-");
        var codes = new List<int>();

        foreach (var part in joined.Split(new[] { ' ', ',', '.', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = part.StartsWith("JOB", StringComparison.OrdinalIgnoreCase) ? new[] { part } : part.Split('-');

            if (ends.Length > 2 || PieceId(ends[0]) is not { } first || PieceId(ends[^1]) is not { } last
                || last < first || last - first >= 200
                || codes.Count + (last - first + 1) > MaxCodes)
                return null;

            codes.AddRange(Enumerable.Range(first, last - first + 1));
        }

        return codes;
    }

    /// <summary>Movimientos de la bitacora que el administrador conviene que mire.</summary>
    public static readonly string[] OddActions =
    {
        "Contraseña rechazada", "Entrada bloqueada", "Faltante en caja", "Caja incompleta", "Caja reabierta",
        "Vale nuevo", "Vale de otro cliente", "Anticipo por confirmar", "Devolución", "Dinero devuelto",
        "Prenda quitada", "Salida de caja", "Descuento"
    };

    public static string Name(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Card => "Tarjeta",
        PaymentMethod.Transfer => "Transferencia",
        PaymentMethod.Exchange => "Prenda que regresó",
        _ => "Vale"
    };

    public static string Name(SpecialOrderStatus status) => status switch
    {
        SpecialOrderStatus.Pending => "Pendiente",
        SpecialOrderStatus.Searching => "Buscando",
        SpecialOrderStatus.Found => "Ya llegó",
        SpecialOrderStatus.WaitingForCustomer => "Avisado",
        SpecialOrderStatus.Completed => "Entregado",
        _ => "Cancelado"
    };

    public static string Name(Customer customer) => $"{customer.FirstName} {customer.LastName}";
}
