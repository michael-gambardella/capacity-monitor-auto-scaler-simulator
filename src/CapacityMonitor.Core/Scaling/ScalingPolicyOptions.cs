namespace CapacityMonitor.Core.Scaling;

public sealed class ScalingPolicyOptions
{
    public int MinNodes { get; init; } = 1;
    public int MaxNodes { get; init; } = 10;

    // Scale up if avg load >= this threshold
    public double ScaleUpThreshold { get; init; } = 0.75;

    // Scale down if avg load <= this threshold
    public double ScaleDownThreshold { get; init; } = 0.30;

    // Prevent thrashing
    public TimeSpan Cooldown { get; init; } = TimeSpan.FromSeconds(30);
}