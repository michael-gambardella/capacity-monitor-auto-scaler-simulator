using CapacityMonitor.Core.Models;

namespace CapacityMonitor.Core.Scaling;

public sealed class ScalingPolicy
{
    private readonly ScalingPolicyOptions _options;

    public ScalingPolicy(ScalingPolicyOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        Validate(options);
    }

    public ScalingDecision Evaluate(
        IReadOnlyList<Node> nodes,
        DateTimeOffset now,
        DateTimeOffset? lastScaleEventAtUtc)
    {
        if (nodes is null) throw new ArgumentNullException(nameof(nodes));
        if (nodes.Count == 0)
        {
            // MVP safety: if somehow empty, recommend minimum
            return new ScalingDecision(
                Delta: _options.MinNodes,
                Reason: "Cluster had 0 nodes; restoring to MinNodes.",
                EvaluatedAt: now);
        }

        if (IsInCooldown(now, lastScaleEventAtUtc))
        {
            return new ScalingDecision(
                Delta: 0,
                Reason: "Cooldown active; no scaling action taken.",
                EvaluatedAt: now);
        }

        var healthy = nodes.Where(n => n.Status == NodeStatus.Healthy).ToList();
        var count = nodes.Count;

        // If everything is unhealthy, do not thrash—surface reason
        if (healthy.Count == 0)
        {
            return new ScalingDecision(
                Delta: 0,
                Reason: "All nodes unhealthy; no scaling action taken.",
                EvaluatedAt: now);
        }

        var avgLoad = healthy.Average(n => Clamp01(n.Load));

        // Scale up
        if (avgLoad >= _options.ScaleUpThreshold && count < _options.MaxNodes)
        {
            return new ScalingDecision(
                Delta: +1,
                Reason: $"Scale up: avgLoad={avgLoad:0.00} >= {_options.ScaleUpThreshold:0.00}.",
                EvaluatedAt: now);
        }

        // Scale down
        if (avgLoad <= _options.ScaleDownThreshold && count > _options.MinNodes)
        {
            return new ScalingDecision(
                Delta: -1,
                Reason: $"Scale down: avgLoad={avgLoad:0.00} <= {_options.ScaleDownThreshold:0.00}.",
                EvaluatedAt: now);
        }

        return new ScalingDecision(
            Delta: 0,
            Reason: $"No-op: avgLoad={avgLoad:0.00} within thresholds.",
            EvaluatedAt: now);
    }

    private bool IsInCooldown(DateTimeOffset now, DateTimeOffset? lastScaleEventAtUtc)
    {
        if (lastScaleEventAtUtc is null) return false;
        return (now - lastScaleEventAtUtc.Value) < _options.Cooldown;
    }

    private static double Clamp01(double value) => Math.Max(0.0, Math.Min(1.0, value));

    private static void Validate(ScalingPolicyOptions options)
    {
        if (options.MinNodes < 0) throw new ArgumentOutOfRangeException(nameof(options.MinNodes));
        if (options.MaxNodes < 1) throw new ArgumentOutOfRangeException(nameof(options.MaxNodes));
        if (options.MinNodes > options.MaxNodes) throw new ArgumentException("MinNodes must be <= MaxNodes.");
        if (options.ScaleDownThreshold < 0 || options.ScaleDownThreshold > 1) throw new ArgumentOutOfRangeException(nameof(options.ScaleDownThreshold));
        if (options.ScaleUpThreshold < 0 || options.ScaleUpThreshold > 1) throw new ArgumentOutOfRangeException(nameof(options.ScaleUpThreshold));
        if (options.ScaleDownThreshold > options.ScaleUpThreshold) throw new ArgumentException("ScaleDownThreshold must be <= ScaleUpThreshold.");
        if (options.Cooldown < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options.Cooldown));
    }
}