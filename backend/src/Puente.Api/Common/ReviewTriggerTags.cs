namespace Puente.Api.Common;

/// <summary>
/// Etiquetas negativas que envían la cuenta evaluada a revisión manual.
/// No bloquean la cuenta por sí solas.
/// </summary>
public static class ReviewTriggerTags
{
    public const string FakeIdentity = "Identidad falsa";
    public const string NotStudent = "No es estudiante";
    public const string NotEmployer = "No es empleador";

    public static readonly string[] All =
    [
        FakeIdentity,
        NotStudent,
        NotEmployer,
    ];
}
