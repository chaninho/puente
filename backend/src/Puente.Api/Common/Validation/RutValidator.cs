using System.Globalization;
using System.Text.RegularExpressions;

namespace Puente.Api.Common.Validation;

public static partial class RutValidator
{
    [GeneratedRegex(@"^[0-9]+[0-9K]$")]
    private static partial Regex NormalizedRutRegex();

    public static string Normalize(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut)) return string.Empty;
        var cleaned = new string(rut.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return cleaned;
    }

    public static string Format(string? rut)
    {
        var normalized = Normalize(rut);
        if (normalized.Length < 2) return normalized;

        var body = normalized[..^1];
        var dv = normalized[^1];
        var grouped = long.TryParse(body, out var number)
            ? number.ToString("N0", new CultureInfo("es-CL"))
            : body;
        return $"{grouped}-{dv}";
    }

    public static bool IsValid(string? rut)
    {
        var normalized = Normalize(rut);
        if (normalized.Length is < 2 or > 9) return false;
        if (!NormalizedRutRegex().IsMatch(normalized)) return false;

        var body = normalized[..^1];
        var dv = normalized[^1];
        if (!int.TryParse(body, out _)) return false;

        var expected = CalculateDv(body);
        return expected == dv;
    }

    public static char CalculateDv(string body)
    {
        var sum = 0;
        var multiplier = 2;

        for (var i = body.Length - 1; i >= 0; i--)
        {
            sum += (body[i] - '0') * multiplier;
            multiplier = multiplier == 7 ? 2 : multiplier + 1;
        }

        var remainder = 11 - (sum % 11);
        return remainder switch
        {
            11 => '0',
            10 => 'K',
            _ => (char)('0' + remainder),
        };
    }
}
