namespace Atlas.Models.Shared;

/// <summary>Colores comunes que se ofrecen como botones al capturar existencias.</summary>
public static class Colors
{
    /// <summary>Chiste local de la tienda. Siempre va al final.</summary>
    public const string Joke = "Verde petróleo pero claro como quemado";

    public static readonly string[] Common =
    {
        "Negro", "Blanco", "Gris", "Gris oxford", "Azul", "Azul marino", "Azul cielo", "Mezclilla", "Turquesa",
        "Rojo", "Vino", "Rosa", "Palo de rosa", "Fucsia", "Coral", "Naranja", "Terracota", "Amarillo", "Mostaza",
        "Verde", "Verde militar", "Verde menta", "Morado", "Lila", "Café", "Camel", "Caqui", "Beige",
        "Crema", "Hueso", "Dorado", "Plateado", "Multicolor", "Estampado", "Único", Joke
    };

    public static readonly string[] CommonSizes =
    {
        "XCH", "CH", "M", "G", "XG", "28", "30", "32", "34", "36", "38", "Unitalla"
    };

    /// <summary>Tono del circulo de cada color. Los colores escritos a mano salen en blanco.</summary>
    public static string Swatch(string color) => color switch
    {
        "Negro" => "#151515", "Blanco" => "#ffffff", "Gris" => "#8b8f98", "Gris oxford" => "#484b52", "Azul" => "#1433b0",
        "Azul marino" => "#14245c", "Azul cielo" => "#8fc7ee", "Mezclilla" => "#4a6d9c", "Turquesa" => "#1fb5ad",
        "Rojo" => "#c4252b", "Vino" => "#6e1b35", "Rosa" => "#f2a0bd", "Palo de rosa" => "#c48b8b", "Fucsia" => "#d6247f",
        "Coral" => "#f4735f", "Naranja" => "#e8772e", "Terracota" => "#b85c3c", "Amarillo" => "#f2c737", "Mostaza" => "#c2931b",
        "Verde" => "#1f8a4c", "Verde militar" => "#5b6236", "Verde menta" => "#a8e0c4", Joke => "#006a4e", "Morado" => "#6b3fa0",
        "Lila" => "#bfa3df", "Café" => "#6b4a32", "Camel" => "#b98a54", "Caqui" => "#a89a6a", "Beige" => "#d8c3a0",
        "Crema" => "#f4ead2", "Hueso" => "#eae6da", "Dorado" => "#c9a227", "Plateado" => "#c3c7cf",
        "Multicolor" => "conic-gradient(#c4252b, #f2c737, #1f8a4c, #1433b0, #6b3fa0, #c4252b)",
        "Estampado" => "repeating-linear-gradient(45deg, #1433b0 0 5px, #fff 5px 10px)",
        _ => "#ffffff"
    };
}
