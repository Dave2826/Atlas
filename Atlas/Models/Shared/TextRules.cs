using System.Globalization;
using System.Text.RegularExpressions;

namespace Atlas.Models.Shared;

/// <summary>
/// Acomoda lo que se escribe antes de guardarlo: mayusculas y ceros puestos en lugar de la letra O.
/// No corrige ortografia. La misma regla esta en site.js para que se vea al capturar.
/// </summary>
public static partial class TextRules
{
    private static readonly CultureInfo Mexico = CultureInfo.GetCultureInfo("es-MX");

    private static readonly HashSet<string> Uppercase = new(StringComparer.OrdinalIgnoreCase)
    {
        "XCH", "CH", "XG", "XXG", "XXXG"
    };

    /// <summary>Para nombres de producto, descripciones y colores: "BLUSA Torer0" queda "Blusa torero".</summary>
    public static string? Sentence(string? text)
    {
        var words = Words(text);
        if (words.Length == 0)
            return null;

        var startOfSentence = true;
        for (var i = 0; i < words.Length; i++)
        {
            var word = FixZeros(words[i]);
            if (Uppercase.Contains(word))
                word = word.ToUpper(Mexico);
            else
            {
                word = word.ToLower(Mexico);
                if (startOfSentence)
                    word = Capitalize(word);
            }

            startOfSentence = word.EndsWith('.');
            words[i] = word;
        }

        return string.Join(' ', words);
    }

    /// <summary>Para marcas y catalogos: cada palabra con mayuscula. Siglas cortas como GAP o H&amp;M se respetan.</summary>
    public static string Name(string? text)
    {
        var words = Words(text);
        for (var i = 0; i < words.Length; i++)
        {
            var word = FixZeros(words[i]);
            var lower = word.ToLower(Mexico);

            if (word.Contains('&') || Uppercase.Contains(word))
                word = word.ToUpper(Mexico);
            else if (i > 0 && lower is "de" or "del" or "y" or "para" or "la" or "el" or "con")
                word = lower;
            else if (!(word.Length <= 3 && word == word.ToUpper(Mexico)))
                word = Capitalize(lower);

            words[i] = word;
        }

        return string.Join(' ', words);
    }

    private static string[] Words(string? text) =>
        (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static string Capitalize(string word)
    {
        for (var i = 0; i < word.Length; i++)
        {
            if (char.IsLetter(word[i]))
                return word[..i] + char.ToUpper(word[i], Mexico) + word[(i + 1)..];
            if (char.IsDigit(word[i]))
                break;
        }

        return word;
    }

    // Solo en palabras con al menos dos letras y sin otros numeros: "Torer0" si, "3D" y "100pzas" no
    private static string FixZeros(string word) =>
        word.Count(char.IsLetter) >= 2 && !OtherDigits().IsMatch(word) ? word.Replace('0', 'o') : word;

    [GeneratedRegex("[1-9]")]
    private static partial Regex OtherDigits();
}
