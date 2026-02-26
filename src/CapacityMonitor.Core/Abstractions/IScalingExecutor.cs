using CapacityMonitor.Core.Scaling;
using CapacityMonitor.Core.State;

namespace CapacityMonitor.Core.Abstractions;

public interface IScalingExecutor
{
    ClusterSnapshot Apply(ClusterSnapshot snapshot, ScalingDecision decision);
}
