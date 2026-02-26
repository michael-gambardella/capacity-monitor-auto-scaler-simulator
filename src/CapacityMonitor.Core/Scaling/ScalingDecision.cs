namespace CapacityMonitor.Core.Scaling;

public sealed record ScalingDecision(
    int Delta,              // +N scale up, -N scale down, 0 no-op
    string Reason,
    DateTimeOffset EvaluatedAt
);