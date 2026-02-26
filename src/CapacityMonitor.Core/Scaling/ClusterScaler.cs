using CapacityMonitor.Core.Models;

namespace CapacityMonitor.Core.Scaling;

public static class ClusterScaler
{
    public static IReadOnlyList<Node> ApplyDelta(IReadOnlyList<Node> nodes, int delta)
    {
        if (nodes is null) throw new ArgumentNullException(nameof(nodes));
        if (delta == 0) return nodes;

        var list = nodes.ToList();
        var totalLoad = list.Sum(n => n.Load);

        if (delta > 0)
        {
            for (var i = 0; i < delta; i++)
            {
                list.Add(new Node(
                    Id: NextId(list),
                    Status: NodeStatus.Healthy,
                    Load: 0.0
                ));
            }
        }
        else
        {
            for (var i = 0; i < Math.Abs(delta) && list.Count > 0; i++)
            {
                var toRemove = list.OrderByDescending(n => n.Id).First();
                list.Remove(toRemove);
            }
        }

        // Simulate load-balancer redistribution: total system load is
        // preserved and spread evenly across the new topology.  This
        // prevents both the "0.0 drags avg down" oscillation and the
        // "avg stays pinned high" runaway-scale-up problem.
        if (list.Count > 0)
        {
            var perNode = Clamp01(totalLoad / list.Count);
            list = list.Select(n => n with { Load = perNode }).ToList();
        }

        return list.OrderBy(n => n.Id).ToList();
    }

    private static double Clamp01(double value) => Math.Max(0.0, Math.Min(1.0, value));

    private static string NextId(List<Node> nodes)
    {
        var max = 0;
        foreach (var n in nodes)
        {
            if (n.Id.StartsWith("n", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(n.Id[1..], out var num)
                && num > max)
            {
                max = num;
            }
        }
        return $"n{max + 1}";
    }
}