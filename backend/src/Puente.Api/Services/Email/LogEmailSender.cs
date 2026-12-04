namespace Puente.Api.Services;

/// <summary>
/// Implementación de desarrollo: no envía correo real, deja el contenido en el log.
/// Puede eliminarse sin tocar AuthService ni el resto del envío de correos.
/// </summary>
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "Correo de verificación (proveedor Log). Destinatario: {Email}. Código: {Code}. Vence en {ExpiryMinutes} minutos.",
            email,
            code,
            expiryMinutes);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "Correo de recuperación (proveedor Log). Destinatario: {Email}. Código: {Code}. Vence en {ExpiryMinutes} minutos.",
            email,
            code,
            expiryMinutes);
        return Task.CompletedTask;
    }

    public Task SendStudentVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "Correo de verificación de estudiante (proveedor Log). Destinatario: {Email}. Código: {Code}. Vence en {ExpiryMinutes} minutos.",
            email,
            code,
            expiryMinutes);
        return Task.CompletedTask;
    }
}
