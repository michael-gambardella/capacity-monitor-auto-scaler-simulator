using CapacityMonitor.Core.Models;
using CapacityMonitor.Core.Scaling;
using Xunit;

namespace CapacityMonitor.Tests.Scaling;

public sealed class ScalingPolicyTests
{
    private static ScalingPolicy CreatePolicy() =>
        new(new ScalingPolicyOptions
        {
            MinNodes = 1,
            MaxNodes = 5,
            ScaleUpThreshold = 0.75,
            ScaleDownThreshold = 0.30,
            Cooldown = TimeSpan.FromSeconds(30)
        });

    [Fact]
    public void ScaleUp_WhenAverageLoadExceedsThreshold()
    {
        var policy = CreatePolicy();
        var now = DateTimeOffset.UtcNow;

        var nodes = new[]
        {
            new Node("n1", NodeStatus.Healthy, 0.90),
            new Node("n2", NodeStatus.Healthy, 0.80),
        };

        var decision = policy.Evaluate(nodes, now, lastScaleEventAtUtc: null);

        Assert.Equal(+1, decision.Delta);
        Assert.Contains("Scale up", decision.Reason);
    }

    [Fact]
    public void NoOp_WhenInCooldown()
    {
        var policy = CreatePolicy();
        var now = DateTimeOffset.UtcNow;
        var last = now - TimeSpan.FromSeconds(10);

        var nodes = new[]
        {
            new Node("n1", NodeStatus.Healthy, 0.99),
            new Node("n2", NodeStatus.Healthy, 0.99),
        };

        var decision = policy.Evaluate(nodes, now, last);

        Assert.Equal(0, decision.Delta);
        Assert.Contains("Cooldown", decision.Reason);
    }
}