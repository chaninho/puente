using System.ComponentModel.DataAnnotations;

namespace Puente.Api.Common.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ChileanRutAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        return value is string rut && RutValidator.IsValid(rut);
    }

    public override string FormatErrorMessage(string name) =>
        $"{name} no es un RUT chileno válido (revisa el dígito verificador).";
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ChileanPhoneAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        if (value is not string phone) return false;
        var normalized = Normalize(phone);
        return normalized.Length == 12
               && normalized.StartsWith("+569", StringComparison.Ordinal)
               && normalized[4..].All(char.IsDigit);
    }

    public static string Normalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
        return new string(phone.Where(c => c is '+' || char.IsDigit(c)).ToArray());
    }

    public override string FormatErrorMessage(string name) =>
        $"{name} debe tener el formato chileno +56 9 seguido de 8 dígitos.";
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PersonNameAttribute : ValidationAttribute
{
    private static readonly System.Text.RegularExpressions.Regex NameRegex = new(
        @"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]+(?: [A-Za-zÁÉÍÓÚÜÑáéíóúüñ]+)*$",
        System.Text.RegularExpressions.RegexOptions.Compiled);

    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        if (value is not string name) return false;
        var trimmed = name.Trim();
        return trimmed.Length is >= 2 and <= 20 && NameRegex.IsMatch(trimmed);
    }

    public override string FormatErrorMessage(string name) =>
        $"{name} debe tener entre 2 y 20 caracteres, solo letras (incluidas tildes y ñ) y espacios entre palabras.";
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is true;

    public override string FormatErrorMessage(string name) => $"Debes confirmar {name}.";
}
