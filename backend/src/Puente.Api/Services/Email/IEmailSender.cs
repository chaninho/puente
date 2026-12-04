namespace Puente.Api.Services;

/// <summary>
/// Transporte de correo aislado de la lógica de autenticación.
/// Se puede reemplazar o eliminar la implementación de consola sin tocar AuthService.
/// </summary>
public interface IEmailSender
{
    Task SendVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default);

    Task SendStudentVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default);
}

public sealed record EmailContent(string Subject, string PlainText, string Html);
