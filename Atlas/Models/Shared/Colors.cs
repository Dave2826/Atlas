namespace Atlas.Models.Shared;

/// <summary>Colores comunes que se ofrecen como botones al capturar existencias.</summary>
public static class Colors
{
    public static readonly string[] Common =
    {
        "Negro", "Blanco", "Gris", "Azul", "Azul marino", "Azul cielo", "Mezclilla", "Turquesa",
        "Rojo", "Vino", "Rosa", "Fucsia", "Coral", "Naranja", "Amarillo", "Mostaza",
        "Verde", "Verde militar", "Verde menta", "Verde petróleo pero claro como quemado", "Morado", "Lila", "Café", "Camel", "Beige",
        "Crema", "Dorado", "Plateado", "Multicolor", "Estampado", "Único"
    };

    public static readonly string[] CommonSizes =
    {
        "XCH", "CH", "M", "G", "XG", "28", "30", "32", "34", "36", "38", "Unitalla"
    };

    /// <summary>Tono del circulo de cada color. Los colores escritos a mano salen en blanco.</summary>
    public static string Swatch(string color) => color switch
    {
        "Negro" => "#151515", "Blanco" => "#ffffff", "Gris" => "#8b8f98", "Azul" => "#1433b0",
        "Azul marino" => "#14245c", "Azul cielo" => "#8fc7ee", "Mezclilla" => "#4a6d9c", "Turquesa" => "#1fb5ad",
        "Rojo" => "#c4252b", "Vino" => "#6e1b35", "Rosa" => "#f2a0bd", "Fucsia" => "#d6247f",
        "Coral" => "#f4735f", "Naranja" => "#e8772e", "Amarillo" => "#f2c737", "Mostaza" => "#c2931b",
        "Verde" => "#1f8a4c", "Verde militar" => "#5b6236", "Verde menta" => "#a8e0c4", "Verde petróleo pero claro como quemado" => "#006a4e", "Morado" => "#6b3fa0",
        "Lila" => "#bfa3df", "Café" => "#6b4a32", "Camel" => "#b98a54", "Beige" => "#d8c3a0",
        "Crema" => "#f4ead2", "Dorado" => "#c9a227", "Plateado" => "#c3c7cf",
        "Multicolor" => "conic-gradient(#c4252b, #f2c737, #1f8a4c, #1433b0, #6b3fa0, #c4252b)",
        "Estampado" => "repeating-linear-gradient(45deg, #1433b0 0 5px, #fff 5px 10px)",
        _ => "#ffffff"
    };
}
