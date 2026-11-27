using Application.Ticketing.Commands.ReleaseExpiredHolds;
using MediatR;

namespace Api.BackgroundServices;

/// <summary>
/// Servicio en segundo plano que libera periódicamente las reservas temporales de asientos vencidas.
/// </summary>
public sealed class ExpiredHoldCleanupService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ExpiredHoldCleanupService> logger) : BackgroundService
{
    private const int DefaultIntervalSeconds = 30;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = configuration.GetValue("HoldCleanup:IntervalSeconds", DefaultIntervalSeconds);
        if (intervalSeconds <= 0)
        {
            intervalSeconds = DefaultIntervalSeconds;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
                await ReleaseExpiredHoldsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error inesperado al limpiar reservas temporales vencidas.");
            }
        }
    }

    private async Task ReleaseExpiredHoldsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var releasedCount = await sender.Send(new ReleaseExpiredHoldsCommand(), cancellationToken);

        if (releasedCount > 0)
        {
            logger.LogInformation("Se liberaron {ReleasedCount} reservas temporales vencidas.", releasedCount);
        }
    }
}
