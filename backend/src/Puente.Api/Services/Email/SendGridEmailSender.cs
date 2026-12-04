using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Puente.Api.Options;

namespace Puente.Api.Services;

/// <summary>
/// Envía correos transaccionales con la API v3 de SendGrid.
/// No requiere SDK adicional: usa HttpClient con la API key configurada fuera del repositorio.
/// </summary>
public sealed class SendGridEmailSender(
    IHttpClientFactory httpClientFactory,
    IOptions<EmailOptions> options,
    ILogger<SendGridEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    public Task SendVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
        => SendAsync(email, EmailTemplates.VerificationCode(code, expiryMinutes), cancellationToken);

    public Task SendPasswordResetCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
        => SendAsync(email, EmailTemplates.PasswordResetCode(code, expiryMinutes), cancellationToken);

    public Task SendStudentVerificationCodeAsync(
        string email,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
        => SendAsync(email, EmailTemplates.StudentVerificationCode(code, expiryMinutes), cancellationToken);

    private async Task SendAsync(string email, EmailContent content, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("sendgrid");

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.SendGrid.BaseUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SendGrid.ApiKey);
        request.Content = JsonContent.Create(new
        {
            personalizations = new[]
            {
                new
                {
                    to = new[] { new { email } },
                },
            },
            from = new
            {
                email = _options.FromAddress,
                name = _options.FromName,
            },
            subject = content.Subject,
            content = new[]
            {
                new { type = "text/plain", value = content.PlainText },
                new { type = "text/html", value = content.Html },
            },
        });

        using var response = await client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        logger.LogError(
            "SendGrid rechazó el correo a {Email}. Estado: {Status}. Detalle: {Body}",
            email,
            (int)response.StatusCode,
            body);

        throw new InvalidOperationException("No se pudo enviar el correo.");
    }
}
