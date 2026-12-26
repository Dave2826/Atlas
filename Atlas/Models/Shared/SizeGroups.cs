namespace Atlas.Models.Shared;

/// <summary>Agrupa las tallas por su nombre para mostrarlas ordenadas al capturar.</summary>
public static class SizeGroups
{
    private static readonly HashSet<string> Letters = new(StringComparer.OrdinalIgnoreCase)
    {
        "XCH", "CH", "M", "G", "XG", "XXG", "XXXG", "Unitalla"
    };

    public static string Of(string size)
    {
        if (Letters.Contains(size))
            return "Chica, mediana, grande";
        if (size.EndsWith(" m"))
            return "Bebé, por meses";
        if (size.StartsWith("Cuello "))
            return "Camisa de vestir, por cuello";
        if (int.TryParse(size, out var number))
        {
            if (number >= 28)
                return "Pantalón por cintura, 28 a 44";
            if (number % 2 == 1)
                return "Dama por número, 3 a 15";
            return "Niñas y niños, 2 a 18";
        }

        return "Otras tallas";
    }
}
