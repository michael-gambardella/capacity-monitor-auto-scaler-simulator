using CapacityMonitor.Core.Abstractions;

namespace CapacityMonitor.Core.State;

public sealed class InMemoryClusterStore : IClusterStore
{
    private readonly object _gate = new();
    private ClusterSnapshot _snapshot;

    public InMemoryClusterStore(ClusterSnapshot seed)
    {
        _snapshot = seed ?? throw new ArgumentNullException(nameof(seed));
    }

    public ClusterSnapshot Get()
    {
        lock (_gate)
        {
            return _snapshot;
        }
    }

    public void Set(ClusterSnapshot snapshot)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
        lock (_gate)
        {
            _snapshot = snapshot;
        }
    }
}