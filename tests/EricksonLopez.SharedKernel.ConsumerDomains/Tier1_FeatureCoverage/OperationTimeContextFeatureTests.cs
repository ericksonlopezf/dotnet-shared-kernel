// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier1_FeatureCoverage;

public sealed class OperationTimeContextFeatureTests
{
    private sealed record TimeSampleEvent : DomainEvent;

    [Fact]
    public void BeginScope_WhenTimestampProvided_FreezesOperationTimeDeterministically()
    {
        var fixedTime = new DateTimeOffset(2026, 10, 31, 14, 30, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            OperationTimeContext.Current.Should().Be(fixedTime);
            OperationTimeContext.CurrentOrUtcNow().Should().Be(fixedTime);

            var evt = new TimeSampleEvent();
            evt.OccurredAt.Should().Be(fixedTime);
        }

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void BeginScope_WhenNested_UnwindsInLifoSequenceUponDisposal()
    {
        var outerTime = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var innerTime = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(outerTime))
        {
            OperationTimeContext.CurrentOrUtcNow().Should().Be(outerTime);

            using (OperationTimeContext.BeginScope(innerTime))
            {
                OperationTimeContext.CurrentOrUtcNow().Should().Be(innerTime);
            }

            OperationTimeContext.CurrentOrUtcNow().Should().Be(outerTime);
        }

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void Dispose_WhenScopesDisposedOutOfOrder_PreservesRemainingStackIntegrity()
    {
        var time1 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var time2 = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);

        var scope1 = OperationTimeContext.BeginScope(time1);
        var scope2 = OperationTimeContext.BeginScope(time2);

        OperationTimeContext.CurrentOrUtcNow().Should().Be(time2);

        // Dispose scope 1 (outer) before scope 2 (inner)
        scope1.Dispose();

        // Scope 2 is still top and intact
        OperationTimeContext.CurrentOrUtcNow().Should().Be(time2);

        scope2.Dispose();
        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void Reset_WhenScopesActive_ClearsAllActiveScopesImmediately()
    {
        var time = new DateTimeOffset(2026, 5, 20, 8, 0, 0, TimeSpan.Zero);
        _ = OperationTimeContext.BeginScope(time);
        _ = OperationTimeContext.BeginScope(time.AddHours(1));

        OperationTimeContext.Reset();

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public async Task BeginScope_AcrossAsyncContinuations_PreservesAmbientScope()
    {
        var fixedTime = new DateTimeOffset(2026, 9, 15, 16, 45, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            await Task.Yield();
            OperationTimeContext.CurrentOrUtcNow().Should().Be(fixedTime);

            await Task.Delay(10);
            OperationTimeContext.CurrentOrUtcNow().Should().Be(fixedTime);
        }
    }

    [Fact]
    public void BeginScope_WithNonZeroOffset_NormalizesToUtc()
    {
        var localTime = new DateTimeOffset(2026, 7, 4, 18, 0, 0, TimeSpan.FromHours(-4)); // EDT

        using (OperationTimeContext.BeginScope(localTime))
        {
            OperationTimeContext.CurrentOrUtcNow().Offset.Should().Be(TimeSpan.Zero);
            OperationTimeContext.CurrentOrUtcNow().Should().Be(localTime.ToUniversalTime());
        }
    }
}
