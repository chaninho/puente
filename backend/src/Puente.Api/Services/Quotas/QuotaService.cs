namespace Puente.Api.Services;

public sealed record QuotaSummaryDto(bool IsEnabled, int? Balance, string? Message);

/// <summary>
/// Punto único para aplicar cupos. En el prototipo se registra una implementación no-op,
/// de modo que el flujo funciona sin límites pero el hook ya existe.
/// </summary>
public interface IQuotaService
{
    Task EnsureCanConsumeAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task ConsumeAsync(Guid studentId, Guid connectionId, CancellationToken cancellationToken = default);
    Task<QuotaSummaryDto> GetSummaryAsync(Guid studentId, CancellationToken cancellationToken = default);
}

public sealed class UnlimitedQuotaService : IQuotaService
{
    public Task EnsureCanConsumeAsync(Guid studentId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task ConsumeAsync(Guid studentId, Guid connectionId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<QuotaSummaryDto> GetSummaryAsync(Guid studentId, CancellationToken cancellationToken = default)
        => Task.FromResult(new QuotaSummaryDto(
            false,
            null,
            "Los cupos están deshabilitados en este prototipo."));
}
