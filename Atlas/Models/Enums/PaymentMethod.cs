namespace Atlas.Models.Enums;

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    Transfer = 3,
    Voucher = 4,
    // Valor de la prenda que el cliente regreso; no es dinero que entre
    Exchange = 5
}