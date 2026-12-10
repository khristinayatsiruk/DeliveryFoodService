using FoodDelivery.Application.Delivery.Tracking;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Api.Workers;

public sealed class DeliverySimulationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TrackingOptions _options;
    private readonly ILogger<DeliverySimulationWorker> _logger;

    public DeliverySimulationWorker(IServiceScopeFactory scopeFactory, IOptions<TrackingOptions> options, ILogger<DeliverySimulationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RestoreAsync(stoppingToken);

        if (!_options.SimulationEnabled)
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(0.5, _options.TickSeconds));
        using var timer = new PeriodicTimer(interval);
        var last = DateTime.UtcNow;

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = DateTime.UtcNow;
            var elapsed = now - last;
            last = now;

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IDeliverySimulator>().TickAsync(elapsed, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Delivery simulation tick failed");
            }
        }
    }

    private async Task RestoreAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var restored = await scope.ServiceProvider.GetRequiredService<IDispatchService>().RestoreActiveDeliveriesAsync(stoppingToken);
            if (restored > 0)
            {
                _logger.LogInformation("Restored {Count} active deliveries", restored);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Active deliveries could not be restored");
        }
    }
}
