# Capacity Monitor

A cluster autoscaler simulation built with ASP.NET Core 8. The system models a pool of compute nodes behind a load balancer, automatically scaling the cluster up or down based on real-time load telemetry and a configurable policy.

## Architecture

```
CapacityMonitor.sln
├── src/
│   ├── CapacityMonitor.Api          # HTTP API + background autoscaler
│   └── CapacityMonitor.Core         # Domain logic (policy, scaling, state)
└── tests/
    └── CapacityMonitor.Tests        # xUnit tests
```

### Core Concepts

| Concept | Description |
|---|---|
| **Node** | A simulated compute instance with an ID, health status, and load (0.0–1.0). |
| **ClusterSnapshot** | Immutable point-in-time view of all nodes and the last scaling timestamp. |
| **ScalingPolicy** | Evaluates the cluster and returns a `ScalingDecision` (+1, -1, or 0) based on average load, thresholds, and cooldown. |
| **ClusterScaler** | Applies a scaling delta to the node list and redistributes load to simulate load-balancer behavior. |
| **ScalingControllerService** | A `BackgroundService` that evaluates the policy on a configurable interval and applies decisions to the cluster store. |

### How Autoscaling Works

1. The background controller ticks every N seconds (default 5).
2. It reads the current `ClusterSnapshot` from the in-memory store.
3. `ScalingPolicy.Evaluate` computes the average load of healthy nodes and compares it against thresholds.
4. If a scale-up or scale-down is needed (and cooldown has elapsed), a `ScalingDecision` with a non-zero delta is returned.
5. `ClusterScaler.ApplyDelta` adds or removes nodes, then redistributes the total system load evenly across the new topology — modeling what a load balancer does when capacity changes.
6. The updated snapshot is written back to the store.

### Scaling Parameters

Configured in `Program.cs`:

| Parameter | Default | Purpose |
|---|---|---|
| `MinNodes` | 1 | Floor — never scale below this |
| `MaxNodes` | 5 | Ceiling — never scale above this |
| `ScaleUpThreshold` | 0.75 | Scale up when avg load >= this |
| `ScaleDownThreshold` | 0.30 | Scale down when avg load <= this |
| `Cooldown` | 30 seconds | Minimum time between scaling actions |

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

```bash
# Clone the repository
git clone <repo-url>
cd capacity-monitor-mvp

# Restore dependencies
dotnet restore

# Run the API
dotnet run --project src/CapacityMonitor.Api
```

The API starts on `http://localhost:5000` (or the port shown in console output). Swagger UI is available at `/swagger` in Development mode.

## Running Tests

```bash
dotnet test
```

## API Endpoints

### `GET /health`

Returns `{ "status": "ok" }`. Use for liveness probes.

### `GET /ready`

Returns `{ "status": "ready" }`. Use for readiness probes.

### `GET /cluster`

Returns the current cluster state.

```json
{
  "nodes": [
    { "id": "n1", "status": 0, "load": 0.50 },
    { "id": "n2", "status": 0, "load": 0.50 }
  ],
  "lastScaleEventAtUtc": null
}
```

### `POST /cluster/events`

Submits load or status updates for existing nodes. Events targeting node IDs that don't exist in the cluster are reported in `skippedNodeIds` rather than silently dropped.

**Request:**

```json
[
  { "type": 0, "nodeId": "n1", "load": 0.90, "status": null },
  { "type": 0, "nodeId": "n2", "load": 0.85, "status": null }
]
```

`type`: `0` = SetLoad, `1` = SetStatus

**Response:**

```json
{
  "nodes": [
    { "id": "n1", "status": 0, "load": 0.90 },
    { "id": "n2", "status": 0, "load": 0.85 }
  ],
  "applied": 2,
  "skippedNodeIds": [],
  "lastScaleEventAtUtc": null
}
```

### `POST /cluster/evaluate`

Runs the scaling policy against the current cluster state and returns the decision without applying it.

```json
{
  "delta": 1,
  "reason": "Scale up: avgLoad=0.88 >= 0.75.",
  "evaluatedAt": "2026-02-26T21:17:00Z",
  "lastScaleEventAtUtc": null
}
```

## Configuration

The background controller reads from `appsettings.json` / `appsettings.Development.json`:

```json
{
  "ScalingController": {
    "Enabled": true,
    "IntervalSeconds": 5
  }
}
```

Set `Enabled` to `false` to disable the background autoscaler and drive scaling manually through the API.

## Design Decisions

- **Load redistribution on scaling** — When a node is added or removed, total system load is preserved and spread evenly across the new topology. This prevents both oscillation (new nodes at 0.0 dragging the average down) and runaway scaling (new nodes inheriting the high average).
- **Cooldown** — A configurable delay between scaling actions prevents thrashing. The thresholds are set so that `ScaleUpThreshold > 2 * ScaleDownThreshold`, which mathematically guarantees a single scale event cannot cross the opposite threshold.
- **Immutable snapshots** — `ClusterSnapshot` and `Node` are records. State transitions produce new instances, making concurrency reasoning straightforward.
- **In-memory store with locking** — The `InMemoryClusterStore` uses a simple lock for thread safety between the API request thread and the background controller.
