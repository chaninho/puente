using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;

namespace Puente.Api.Common.Validation;

public static partial class ContactInfoValidator
{
    [GeneratedRegex(@"[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?:https?://|www\.)\S+|\b[a-z0-9-]+\.(?:com|cl|net|org|info|io|me|app|link|ly|gl|be|co|pe|ar|mx)\b", RegexOptions.Compiled)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"(?<!\d)(?:\+?56[\s.-]?)?(?:9[\s.-]?\d{4}[\s.-]?\d{4}|\d[\s.-]?\d{4}[\s.-]?\d{4})(?!\d)|(?<!\d)\d{8,}(?!\d)", RegexOptions.Compiled)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"(?<![\w.])@[a-z0-9._]{3,}", RegexOptions.Compiled)]
    private static partial Regex HandleRegex();

    [GeneratedRegex(@"\b(?:whatsapp|wsp|telegram|instagram|facebook|correo|email|telefono|celular|llamame|escribeme|contactame)\b", RegexOptions.Compiled)]
    private static partial Regex ContactWordRegex();

    public static bool ContainsContactInfo(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;

        var normalized = Normalize(value);
        return EmailRegex().IsMatch(normalized)
               || LinkRegex().IsMatch(normalized)
               || PhoneRegex().IsMatch(normalized)
               || HandleRegex().IsMatch(normalized)
               || ContactWordRegex().IsMatch(normalized);
    }

    private static string Normalize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(character) == System.Globalization.UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NoContactInfoAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        return value is string text && !ContactInfoValidator.ContainsContactInfo(text);
    }

    public override string FormatErrorMessage(string name) =>
        $"{name}: no incluyas datos de contacto (correo, teléfono, redes sociales o enlaces).";
}
