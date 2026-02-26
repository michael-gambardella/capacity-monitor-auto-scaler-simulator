namespace CapacityMonitor.Core.State;

public enum ClusterEventType
{
    SetLoad = 0,
    SetStatus = 1
}

public sealed record ClusterEvent(
    ClusterEventType Type,
    string NodeId,
    double? Load,
    int? Status // 0 Healthy, 1 Unhealthy
);