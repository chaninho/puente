namespace Puente.Api.Services;

public sealed record CheckoutSessionRequest(
    Guid EmployerId,
    string PriceId,
    string SuccessUrl,
    string CancelUrl);

public sealed record CheckoutSessionResult(string? SessionId, string? Url, bool Enabled);

/// <summary>
/// Contrato mínimo para activar Stripe post-MVP sin acoplar la lógica de cupos a un SDK.
/// </summary>
public interface IPaymentGateway
{
    bool IsEnabled { get; }
    Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        CheckoutSessionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación del prototipo: no crea sesiones ni cobra.
/// </summary>
public sealed class NullPaymentGateway : IPaymentGateway
{
    public bool IsEnabled => false;

    public Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        CheckoutSessionRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new CheckoutSessionResult(null, null, false));
}
