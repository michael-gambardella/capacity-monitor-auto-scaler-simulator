namespace CapacityMonitor.Core.Models;

public sealed record Node(
    string Id,
    NodeStatus Status,
    double Load // 0.0 to 1.0
);