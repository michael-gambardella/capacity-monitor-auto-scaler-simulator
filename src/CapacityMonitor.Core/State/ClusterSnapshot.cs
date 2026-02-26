using CapacityMonitor.Core.Models;

namespace CapacityMonitor.Core.State;

public sealed record ClusterSnapshot(
    IReadOnlyList<Node> Nodes,
    DateTimeOffset? LastScaleEventAtUtc
);