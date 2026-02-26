using CapacityMonitor.Core.Abstractions;
using CapacityMonitor.Core.Scaling;

namespace CapacityMonitor.Api.Services;

public sealed class ScalingControllerService : BackgroundService
{
    private readonly ILogger<ScalingControllerService> _logger;
    private readonly IClusterStore _store;
    private readonly ScalingPolicy _policy;
    private readonly TimeSpan _interval;
    private readonly bool _enabled;

    public ScalingControllerService(
        ILogger<ScalingControllerService> logger,
        IClusterStore store,
        ScalingPolicy policy,
        IConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));

        _enabled = config.GetValue("ScalingController:Enabled", true);

        var seconds = config.GetValue<int?>("ScalingController:IntervalSeconds") ?? 5;
        _interval = TimeSpan.FromSeconds(Math.Max(1, seconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("Scaling controller disabled (ScalingController:Enabled=false).");
            return;
        }

        _logger.LogInformation("Scaling controller started. Interval={Interval}", _interval);

        using var timer = new PeriodicTimer(_interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    TickOnce();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Scaling controller tick failed");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // normal shutdown
        }

        _logger.LogInformation("Scaling controller stopped.");
    }

    private void TickOnce()
    {
        var now = DateTimeOffset.UtcNow;
        var snapshot = _store.Get();

        var decision = _policy.Evaluate(snapshot.Nodes, now, snapshot.LastScaleEventAtUtc);

        if (decision.Delta == 0)
        {
            _logger.LogDebug("No-op. {Reason}", decision.Reason);
            return;
        }

        var updatedNodes = ClusterScaler.ApplyDelta(snapshot.Nodes, decision.Delta);

        var updated = snapshot with
        {
            Nodes = updatedNodes,
            LastScaleEventAtUtc = now
        };

        _store.Set(updated);

        _logger.LogInformation(
            "Applied scaling: delta={Delta} nodes={OldCount}->{NewCount}. {Reason}",
            decision.Delta,
            snapshot.Nodes.Count,
            updatedNodes.Count,
            decision.Reason
        );
    }
}