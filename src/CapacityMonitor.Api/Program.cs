using CapacityMonitor.Api.Services;
using CapacityMonitor.Core.Abstractions;
using CapacityMonitor.Core.Models;
using CapacityMonitor.Core.Scaling;
using CapacityMonitor.Core.State;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Background controller (interval-based autoscaler)
builder.Services.AddHostedService<ScalingControllerService>();

builder.Services.AddSingleton<IClusterStore>(_ =>
{
    var seedNodes = new[]
    {
        new Node("n1", NodeStatus.Healthy, 0.50),
        new Node("n2", NodeStatus.Healthy, 0.50),
    };

    var seed = new ClusterSnapshot(seedNodes, LastScaleEventAtUtc: null);
    return new InMemoryClusterStore(seed);
});

builder.Services.AddSingleton(new ScalingPolicy(new ScalingPolicyOptions
{
    MinNodes = 1,
    MaxNodes = 5,
    ScaleUpThreshold = 0.75,
    ScaleDownThreshold = 0.30,
    Cooldown = TimeSpan.FromSeconds(30),
}));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/ready", () => Results.Ok(new { status = "ready" }));

app.MapGet("/cluster", (IClusterStore store) =>
{
    var snap = store.Get();
    return Results.Ok(new { nodes = snap.Nodes, lastScaleEventAtUtc = snap.LastScaleEventAtUtc });
});

app.MapPost("/cluster/events", (IClusterStore store, List<ClusterEvent> events) =>
{
    var snap = store.Get();
    var knownIds = snap.Nodes.Select(n => n.Id).ToHashSet();
    var skippedIds = events
        .Where(e => !knownIds.Contains(e.NodeId))
        .Select(e => e.NodeId)
        .Distinct()
        .ToList();

    var updatedNodes = ClusterMutations.Apply(snap.Nodes, events);
    store.Set(snap with { Nodes = updatedNodes });

    return Results.Ok(new
    {
        nodes = updatedNodes,
        applied = events.Count - events.Count(e => skippedIds.Contains(e.NodeId)),
        skippedNodeIds = skippedIds,
        lastScaleEventAtUtc = snap.LastScaleEventAtUtc
    });
});

app.MapPost("/cluster/evaluate", (IClusterStore store, ScalingPolicy policy) =>
{
    var now = DateTimeOffset.UtcNow;
    var snap = store.Get();
    var decision = policy.Evaluate(snap.Nodes, now, snap.LastScaleEventAtUtc);

    return Results.Ok(new
    {
        decision.Delta,
        decision.Reason,
        decision.EvaluatedAt,
        lastScaleEventAtUtc = snap.LastScaleEventAtUtc
    });
});

app.Run();