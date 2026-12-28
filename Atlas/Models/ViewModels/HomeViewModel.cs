namespace Atlas.Models.ViewModels;

public enum PendingKind { Price, Empty }

// Un producto con pocas piezas y lo que todavia queda de el
public record LowProduct(int ProductId, string Name, string? Type, int Pieces, string Left);

public record HomePending(int ProductId, string Name, string Reason, PendingKind Kind);

// Algo de un cliente que conviene revisar
public record HomeNotice(string Controller, string Action, int Id, string Title, string Reason);

public class HomeViewModel
{
    // Hora de entrada de hoy, si sigue en turno
    public DateTime? ShiftStart { get; set; }

    // Un dia de caja que nadie cerro
    public DateOnly? UnclosedDay { get; set; }

    // Solo para el administrador: lo raro de la semana
    public List<Atlas.Models.Entities.AuditEntry> Review { get; set; } = new();

    public int ReviewTotal { get; set; }

    public Atlas.Models.Entities.CashSession? Cash { get; set; }

    // Solo para el administrador: la ultima caja que no quedo bien
    public Atlas.Models.Entities.CashSession? CashAlert { get; set; }

    // Solo para el administrador
    public RentModel? Rent { get; set; }

    public List<HomeNotice> Customers { get; set; } = new();
    public int CustomersTotal { get; set; }
    public int ProductCount { get; set; }
    public int PieceCount { get; set; }
    public List<LowProduct> Low { get; set; } = new();
    public int LowTotal { get; set; }

    public List<HomePending> Pending { get; set; } = new();
    public int PendingTotal { get; set; }
}
