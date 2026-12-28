using System.Security.Claims;
using Atlas.Data;
using Atlas.Models.Entities;
using Atlas.Models.Enums;
using Atlas.Models.Shared;
using Atlas.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Services;

/// <summary>
/// Operaciones que comparten venta, apartados, pedidos y vales.
/// Ningun metodo guarda: quien lo usa llama a SaveChanges una sola vez.
/// </summary>
public class StoreService
{
    private readonly AtlasDbContext _context;

    private readonly AttemptLimiter _limiter;

    public StoreService(AtlasDbContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    public async Task<List<ProductPiece>> PiecesAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();

        var pieces = await _context.ProductPieces
            .Include(p => p.ProductSizeStock).ThenInclude(s => s.Product)
            .Where(p => list.Contains(p.ProductPieceId))
            .ToListAsync();

        return pieces.OrderBy(p => list.IndexOf(p.ProductPieceId)).ToList();
    }

    public static decimal? Price(ProductPiece piece) =>
        piece.ProductSizeStock.Product.SalePrice + piece.ProductSizeStock.PriceAdjustment;

    public const string Inactive = "Ese producto está desactivado. Para venderlo, pide al administrador que lo reactive.";

    // Un producto desactivado ya no se ofrece, aunque queden piezas
    public static bool Offered(ProductPiece piece) => piece.ProductSizeStock.Product.IsActive;

    // Sale de las existencias (venta, apartado o pedido apartado)
    public static void Take(ProductPiece piece, PieceStatus status)
    {
        if (piece.Status == PieceStatus.Available)
            piece.ProductSizeStock.Quantity--;

        piece.Status = status;
    }

    // Regresa a las existencias
    public static void Release(ProductPiece piece)
    {
        if (piece.Status is PieceStatus.Reserved or PieceStatus.Sold)
        {
            piece.ProductSizeStock.Quantity++;
            piece.Status = PieceStatus.Available;
        }
    }

    /// <summary>Anticipo que dejo el cliente al encargar.</summary>
    public async Task<decimal> OrderDepositAsync(int orderId)
    {
        var reference = OrderReference(orderId);

        return await _context.Vouchers
            .Where(v => v.SourceType == VoucherSourceType.OrderDeposit && v.SourceReference == reference)
            .SumAsync(v => v.OriginalAmount);
    }

    public static string OrderReference(int orderId) => $"Pedido {orderId}";

    /// <summary>De estos pedidos, cuales ya tienen dinero del cliente.</summary>
    public async Task<HashSet<int>> PaidOrdersAsync(IReadOnlyCollection<int> orderIds)
    {
        var references = orderIds.ToDictionary(OrderReference, id => id);
        var paid = await _context.Vouchers
            .Where(v => v.SourceType == VoucherSourceType.OrderDeposit && references.Keys.Contains(v.SourceReference!))
            .Select(v => v.SourceReference!)
            .ToListAsync();

        return paid.Select(r => references[r]).ToHashSet();
    }

    /// <summary>
    /// La prenda que este pedido tiene guardada. Solo se guarda si el cliente dejo dinero;
    /// sin anticipo sigue en exhibicion y otra persona puede comprarla, apartarla o encargarla.
    /// </summary>
    public async Task<int?> HeldPieceAsync(SpecialOrder? order)
    {
        if (order?.ProductPieceId is not int pieceId || await OrderDepositAsync(order.SpecialOrderId) <= 0)
            return null;

        var reserved = await _context.ProductPieces
            .AnyAsync(p => p.ProductPieceId == pieceId && p.Status == PieceStatus.Reserved);
        var onLayaway = await _context.LayawayItems
            .AnyAsync(i => i.ProductPieceId == pieceId && i.Status == LayawayItemStatus.Pending);

        return reserved && !onLayaway ? pieceId : null;
    }

    public async Task<List<CustomerOption>> CustomerOptionsAsync()
    {
        var today = StoreRules.Today;
        var customers = await _context.Customers
            .Include(c => c.Vouchers)
            .OrderBy(c => c.FirstName).ThenBy(c => c.LastName)
            .ToListAsync();

        return customers
            .Select(c => new CustomerOption(c.CustomerId, StoreRules.Name(c), StoreRules.Balance(c.Vouchers, today)))
            .ToList();
    }

    /// <summary>El cliente elegido o el nuevo que se escribio. Error si faltan datos.</summary>
    public async Task<(Customer? Customer, string? Error)> ResolveAsync(CustomerChoice choice)
    {
        var first = TextRules.Name(choice.FirstName);
        var last = TextRules.Name(choice.LastName);

        if (!string.IsNullOrEmpty(first) || !string.IsNullOrEmpty(last))
        {
            if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(last))
                return (null, "El cliente nuevo necesita nombre y apellido.");

            if (first.Length > 150 || last.Length > 150 || choice.Phone?.Length > 50)
                return (null, "El nombre o el teléfono son demasiado largos.");

            var existing = await _context.Customers.Include(c => c.Vouchers)
                .FirstOrDefaultAsync(c => c.FirstName == first && c.LastName == last);

            if (existing != null)
                return (existing, null);

            var customer = new Customer { FirstName = first, LastName = last, Phone = choice.Phone?.Trim() };
            _context.Customers.Add(customer);

            return (customer, null);
        }

        return (await _context.Customers.Include(c => c.Vouchers)
            .FirstOrDefaultAsync(c => c.CustomerId == choice.CustomerId), null);
    }

    // Dinero a favor. Cada vez que se deja dinero se renuevan los vales vigentes del cliente
    public Voucher AddVoucher(Customer customer, decimal amount, VoucherSourceType source, string? reference)
    {
        var today = StoreRules.Today;
        var expires = StoreRules.FromDate(today.AddDays(StoreRules.VoucherDays));

        foreach (var old in customer.Vouchers.Where(v => StoreRules.IsUsable(v, today)))
            old.ExpirationDate = expires;

        var voucher = new Voucher
        {
            Customer = customer,
            OriginalAmount = amount,
            RemainingAmount = amount,
            ExpirationDate = expires,
            Status = VoucherStatus.Active,
            SourceType = source,
            SourceReference = reference
        };
        customer.Vouchers.Add(voucher);
        _context.Vouchers.Add(voucher);

        return voucher;
    }

    /// <summary>Gasta del vale del cliente y deja el movimiento. Null si no le alcanza.</summary>
    public List<(Voucher Voucher, decimal Amount)>? SpendVoucher(Customer customer, decimal amount, string type, int? referenceId) =>
        SpendVouchers(customer.Vouchers, amount, type, referenceId);

    public List<(Voucher Voucher, decimal Amount)>? SpendVouchers(IEnumerable<Voucher> vouchers, decimal amount, string type, int? referenceId)
    {
        var spent = StoreRules.Spend(vouchers, amount, StoreRules.Today);

        foreach (var (voucher, part) in spent ?? new())
            voucher.VoucherTransactions.Add(new VoucherTransaction { Amount = part, TransactionType = type, ReferenceId = referenceId });

        return spent;
    }

    /// <summary>
    /// Cambios delicados. Pasa quien tiene el rol; los demas necesitan la contrasena de un administrador ahi mismo.
    /// </summary>
    public async Task<(bool Ok, string? AuthorizedBy)> AuthorizeAsync(ClaimsPrincipal user, string? adminPassword, params string[] roles)
    {
        if (roles.Any(user.IsInRole))
            return (true, null);

        if (string.IsNullOrEmpty(adminPassword))
            return (false, null);

        // Tambien se frena a quien prueba la contrasena del administrador desde otra sesion
        var key = "autoriza|" + user.Identity?.Name;

        if (_limiter.Begin(key) == 0)
            return (false, null);

        var admins = await _context.Users
            .Where(u => u.IsActive && u.Role.Name == Roles.Administrator)
            .ToListAsync();

        var admin = admins.FirstOrDefault(a => BCrypt.Net.BCrypt.Verify(adminPassword, a.PasswordHash));

        if (admin != null)
            _limiter.Reset(key);

        if (admin == null)
        {
            // Solo se guarda el aviso: nada de lo que se iba a cambiar
            _context.ChangeTracker.Clear();
            Log(user, "Contraseña rechazada", "Se intentó autorizar con una contraseña incorrecta.");
            await _context.SaveChangesAsync();
            return (false, null);
        }

        return (true, admin.Username);
    }

    /// <summary>Meta y guardado de un mes. Si el mes no tiene meta, sigue la ultima.</summary>
    public async Task<(decimal Goal, decimal Saved, bool Example)> RentAsync(DateOnly month)
    {
        var goal = await _context.RentGoals.Where(g => g.Month <= month)
            .OrderByDescending(g => g.Month).Select(g => (decimal?)g.Amount).FirstOrDefaultAsync();
        var end = month.AddMonths(1);
        var saved = await _context.RentSavings
            .Where(s => s.CancelledAt == null && s.Day >= month && s.Day < end)
            .SumAsync(s => s.Amount);

        return (goal ?? StoreRules.ExampleRent, saved, goal == null);
    }

    /// <summary>El horario de hoy que sigue sin salida.</summary>
    public Task<Shift?> OpenShiftAsync(string username)
    {
        var today = StoreRules.StartUtc(StoreRules.Today);

        return _context.Shifts
            .Where(s => s.User.Username == username && s.End == null && s.Start >= today)
            .OrderByDescending(s => s.Start)
            .FirstOrDefaultAsync();
    }

    /// <summary>Lo que se esta acabando: primero lo que ya no tiene piezas.</summary>
    public async Task<List<LowProduct>> LowStockAsync()
    {
        var products = await _context.Products
            .Include(p => p.ProductType)
            .Include(p => p.ProductSizeStocks)
            .Where(p => p.IsActive && p.ProductSizeStocks.Any()
                && p.ProductSizeStocks.Sum(s => s.Quantity) <= StoreRules.LowStock)
            .ToListAsync();

        return products
            .Select(p => new LowProduct(p.ProductId, p.Name, p.ProductType?.Name,
                p.ProductSizeStocks.Sum(s => s.Quantity),
                string.Join(", ", p.ProductSizeStocks.Where(s => s.Quantity > 0)
                    .Select(s => $"{s.Size} {s.Color.ToLowerInvariant()}"))))
            .OrderBy(p => p.Pieces).ThenBy(p => p.Name)
            .ToList();
    }

    /// <summary>Vales por los que entro dinero: anticipos de pedidos y lo que un cliente dejo.</summary>
    public static IQueryable<Voucher> MoneyIn(IQueryable<Voucher> vouchers) =>
        vouchers.Where(v => v.SourceType == VoucherSourceType.OrderDeposit
            || (v.SourceType == VoucherSourceType.Manual && v.DepositMethod != null));

    /// <summary>
    /// Dinero que se vuelve vale (lo que un cliente deja, o el anticipo de un pedido). Regresa por que no se puede,
    /// o null si se puede: el efectivo tiene que caer en una caja abierta, y lo demas lo registra quien lo revisa.
    /// </summary>
    public async Task<string?> MoneyProblemAsync(ClaimsPrincipal user, PaymentMethod method)
    {
        if (method is not (PaymentMethod.Cash or PaymentMethod.Card or PaymentMethod.Transfer))
            return "Elige cómo lo dejó.";

        if (method != PaymentMethod.Cash)
            return user.CanEditCatalogs() ? null
                : "Con tarjeta o transferencia lo registra la encargada, que revisa que sí haya llegado.";

        return await CashAsync(StoreRules.Today) is { ClosedAt: null } ? null
            : "Para recibir efectivo la caja debe estar abierta.";
    }

    public Task<CashSession?> CashAsync(DateOnly day) =>
        _context.CashSessions.Include(c => c.User).Include(c => c.Expenses).FirstOrDefaultAsync(c => c.Day == day);

    /// <summary>El efectivo que entro y salio ese dia, sin contar el fondo.</summary>
    public async Task<CashDay> CashDayAsync(DateOnly day)
    {
        var start = StoreRules.StartUtc(day);
        var end = StoreRules.StartUtc(day.AddDays(1));
        var sales = await _context.SalePayments
            .Where(p => p.Sale.CreatedAt >= start && p.Sale.CreatedAt < end)
            .GroupBy(p => p.PaymentMethod).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();
        var layaways = await _context.LayawayPayments
            .Where(p => p.CreatedAt >= start && p.CreatedAt < end)
            .GroupBy(p => p.PaymentMethod).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();

        decimal Sum(PaymentMethod method) =>
            sales.Where(p => p.Key == method).Sum(p => p.Sum) + layaways.Where(p => p.Key == method).Sum(p => p.Sum);

        var deposits = await MoneyIn(_context.Vouchers)
            .Where(v => v.CreatedAt >= start && v.CreatedAt < end)
            .GroupBy(v => v.DepositMethod ?? PaymentMethod.Cash).Select(g => new { g.Key, Sum = g.Sum(v => v.OriginalAmount) }).ToListAsync();

        decimal Deposit(PaymentMethod method) => deposits.Where(d => d.Key == method).Sum(d => d.Sum);

        return new CashDay(
            Sum(PaymentMethod.Cash),
            Sum(PaymentMethod.Card) + Deposit(PaymentMethod.Card),
            Sum(PaymentMethod.Transfer) + Deposit(PaymentMethod.Transfer),
            Sum(PaymentMethod.Voucher),
            Deposit(PaymentMethod.Cash),
            await _context.VoucherTransactions
                .Where(t => t.TransactionType == "Devolución de dinero" && t.CreatedAt >= start && t.CreatedAt < end)
                .SumAsync(t => t.Amount));
    }

    /// <summary>Marca las cajas cerradas donde despues se cobro o se devolvio efectivo.</summary>
    public async Task MarkAfterCloseAsync(IEnumerable<CashSession> sessions)
    {
        foreach (var session in sessions.Where(s => s.ClosedAt != null))
        {
            var money = await CashDayAsync(session.Day);
            session.AfterClose = session.OpeningAmount + money.Cash + money.Deposits - money.Refunds
                - session.Expenses.Sum(e => e.Amount) - (session.ExpectedAmount ?? 0);
        }
    }

    /// <summary>Quien tiene permiso vigente para dar de alta productos. Se lee cada vez: quitarlo es inmediato.</summary>
    public Task<User?> ProductAccessAsync(ClaimsPrincipal user)
    {
        var name = user.Identity?.Name;
        var now = DateTime.UtcNow;

        return _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == name && u.IsActive && u.ProductAccessUntil > now);
    }

    public void Log(ClaimsPrincipal user, string action, string detail, string? authorizedBy = null) =>
        _context.AuditEntries.Add(new AuditEntry
        {
            Username = user.Identity?.Name ?? "?",
            AuthorizedBy = authorizedBy,
            Action = action,
            Detail = detail
        });
}
