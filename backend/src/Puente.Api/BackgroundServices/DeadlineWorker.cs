using Puente.Api.Services;

namespace Puente.Api.BackgroundServices;

/// <summary>
/// Cierra conexiones vencidas de forma periódica para que los plazos se
/// respeten incluso si nadie consulta la API.
/// </summary>
public sealed class DeadlineWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<DeadlineWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var connections = scope.ServiceProvider.GetRequiredService<IConnectionService>();
                await connections.ProcessDeadlinesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error al procesar los plazos de conexiones.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
