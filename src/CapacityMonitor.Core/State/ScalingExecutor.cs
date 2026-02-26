using CapacityMonitor.Core.Abstractions;
using CapacityMonitor.Core.Scaling;

namespace CapacityMonitor.Core.State;

public sealed class ScalingExecutor : IScalingExecutor
{
    public ClusterSnapshot Apply(ClusterSnapshot snapshot, ScalingDecision decision)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));

        if (decision.Delta == 0)
            return snapshot;

        var updatedNodes = ClusterScaler.ApplyDelta(snapshot.Nodes, decision.Delta);

        return snapshot with
        {
            Nodes = updatedNodes,
            LastScaleEventAtUtc = decision.EvaluatedAt
        };
    }
}