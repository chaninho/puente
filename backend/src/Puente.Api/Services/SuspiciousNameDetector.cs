using System.Text.RegularExpressions;

namespace Puente.Api.Services;

/// <summary>
/// Detección automática de nombres sospechosos. No bloquea la cuenta:
/// solo genera un motivo para la revisión manual.
/// </summary>
public static class SuspiciousNameDetector
{
    private static readonly char[] Vowels = ['a', 'e', 'i', 'o', 'u'];

    // Secuencias de teclado que no suelen aparecer en nombres reales.
    private static readonly string[] KeyboardPatterns =
    [
        "qwe", "asd", "sdf", "dfg", "zxc", "xcv", "cvb", "vbn", "bnm",
        "jkl", "hjk", "ghj", "klñ",
    ];

    public static string? Detect(
        string firstName,
        string lastName,
        IEnumerable<string> reservedWords)
    {
        var combined = $"{firstName} {lastName}".Trim().ToLowerInvariant();

        foreach (var reservedWord in reservedWords)
        {
            var word = reservedWord.Trim().ToLowerInvariant();
            if (word.Length == 0) continue;

            if (combined.Contains(word, StringComparison.OrdinalIgnoreCase))
                return $"El nombre contiene un término marcado como sospechoso ({word}).";
        }

        foreach (var word in SplitWords(combined))
        {
            var normalized = NormalizeWord(word);

            if (HasRepeatedLetter(normalized))
                return "El nombre contiene tres o más letras iguales seguidas.";

            if (HasConsonantRun(normalized))
                return "El nombre contiene cuatro o más consonantes seguidas.";

            if (HasKeyboardPattern(normalized))
                return "El nombre parece contener una secuencia de teclado.";
        }

        return null;
    }

    private static IEnumerable<string> SplitWords(string value)
        => Regex.Split(value, @"[^\p{L}]+").Where(word => word.Length > 0);

    private static string NormalizeWord(string value)
        => value
            .Replace('á', 'a')
            .Replace('é', 'e')
            .Replace('í', 'i')
            .Replace('ó', 'o')
            .Replace('ú', 'u')
            .Replace('ü', 'u');

    private static bool HasRepeatedLetter(string value)
    {
        var run = 1;

        for (var i = 1; i < value.Length; i++)
        {
            run = value[i] == value[i - 1] ? run + 1 : 1;
            if (run >= 3) return true;
        }

        return false;
    }

    private static bool HasConsonantRun(string value)
    {
        var run = 0;

        foreach (var character in value)
        {
            if (Vowels.Contains(character))
            {
                run = 0;
                continue;
            }

            run++;
            if (run >= 4) return true;
        }

        return false;
    }

    private static bool HasKeyboardPattern(string value)
    {
        foreach (var pattern in KeyboardPatterns)
        {
            if (value.Contains(pattern, StringComparison.Ordinal)) return true;

            var reversed = new string(pattern.Reverse().ToArray());
            if (value.Contains(reversed, StringComparison.Ordinal)) return true;
        }

        return false;
    }
}
