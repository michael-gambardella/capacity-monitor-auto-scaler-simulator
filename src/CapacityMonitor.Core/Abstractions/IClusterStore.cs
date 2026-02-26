using CapacityMonitor.Core.State;

namespace CapacityMonitor.Core.Abstractions;

public interface IClusterStore
{
    ClusterSnapshot Get();
    void Set(ClusterSnapshot snapshot);
}