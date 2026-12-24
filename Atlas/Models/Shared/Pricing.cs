namespace Atlas.Models.Shared;

/// <summary>
/// Precio de venta sugerido: costo mas 30%, redondeado siempre hacia arriba a multiplos de $10.
/// El administrador puede cambiarlo.
/// </summary>
public static class Pricing
{
    public const decimal Markup = 1.30m;
    public const decimal RoundTo = 10m;

    public static decimal Suggest(decimal cost) =>
        Math.Ceiling(cost * Markup / RoundTo) * RoundTo;

    public static string Format(decimal? amount) =>
        amount is null ? "Pendiente" : "$" + amount.Value.ToString("#,##0.00", System.Globalization.CultureInfo.InvariantCulture);
}
