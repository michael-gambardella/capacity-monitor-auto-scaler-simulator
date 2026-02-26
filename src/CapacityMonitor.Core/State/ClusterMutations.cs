using CapacityMonitor.Core.Models;

namespace CapacityMonitor.Core.State;

public static class ClusterMutations
{
    public static IReadOnlyList<Node> Apply(IReadOnlyList<Node> nodes, IEnumerable<ClusterEvent> events)
    {
        if (nodes is null) throw new ArgumentNullException(nameof(nodes));
        if (events is null) throw new ArgumentNullException(nameof(events));

        var map = nodes.ToDictionary(n => n.Id, n => n);

        foreach (var e in events)
        {
            if (!map.TryGetValue(e.NodeId, out var current))
            {
                // MVP choice: ignore unknown node ids
                continue;
            }

            map[e.NodeId] = e.Type switch
            {
                ClusterEventType.SetLoad => current with { Load = Clamp01(e.Load ?? current.Load) },
                ClusterEventType.SetStatus => current with { Status = (NodeStatus)(e.Status ?? (int)current.Status) },
                _ => current
            };
        }

        return map.Values.OrderBy(n => n.Id).ToList();
    }

    private static double Clamp01(double v) => Math.Max(0.0, Math.Min(1.0, v));
}