// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using FsCheck;
using FsCheck.Xunit;
using Xunit;

namespace EricksonLopez.SharedKernel.UnitTests.Common;

public sealed class OperationTimeContextTests
{
    [Fact]
    public void Current_WithoutScope_ShouldBeNull()
    {
        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void CurrentOrUtcNow_WithoutScope_ShouldReturnRecentUtcTime()
    {
        var before = DateTimeOffset.UtcNow;
        var actual = OperationTimeContext.CurrentOrUtcNow();
        var after = DateTimeOffset.UtcNow;

        actual.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public void BeginScope_ShouldSetCurrentTimestamp_AndRevertOnDispose()
    {
        var expected = new DateTimeOffset(2026, 8, 31, 12, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(expected))
        {
            OperationTimeContext.Current.Should().Be(expected);
            OperationTimeContext.CurrentOrUtcNow().Should().Be(expected);
        }

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void BeginScope_NestedScopes_ShouldRestoreParentTimestamp()
    {
        var parentTime = new DateTimeOffset(2026, 8, 31, 10, 0, 0, TimeSpan.Zero);
        var childTime = new DateTimeOffset(2026, 8, 31, 11, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(parentTime))
        {
            OperationTimeContext.Current.Should().Be(parentTime);

            using (OperationTimeContext.BeginScope(childTime))
            {
                OperationTimeContext.Current.Should().Be(childTime);
            }

            OperationTimeContext.Current.Should().Be(parentTime);
        }

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void Dispose_MultipleTimes_ShouldBeIdempotent()
    {
        var expected = new DateTimeOffset(2026, 8, 31, 12, 0, 0, TimeSpan.Zero);
        var scope = OperationTimeContext.BeginScope(expected);

        OperationTimeContext.Current.Should().Be(expected);

        scope.Dispose();
        scope.Dispose();

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void BeginScope_WithDefaultTimestamp_ThrowsArgumentException()
    {
        var act = () => OperationTimeContext.BeginScope(default);
        act.Should().Throw<ArgumentException>()
            .WithParameterName("timestamp")
            .WithMessage("Timestamp cannot be default(DateTimeOffset). (Parameter 'timestamp')");
    }

    [Fact]
    public void Dispose_LastScope_SetsInternalStackToNull()
    {
        OperationTimeContext.Reset();
        var scope = OperationTimeContext.BeginScope(DateTimeOffset.UtcNow);
        GetRawAmbientStack().Should().NotBeNull();

        scope.Dispose();

        GetRawAmbientStack().Should().BeNull();
    }

    [Fact]
    public void Dispose_OutOfOrderScope_DisposingTwice_DoesNotMutateOrRecreateAmbientStack()
    {
        OperationTimeContext.Reset();
        var outer = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 8, 31, 10, 0, 0, TimeSpan.Zero));
        var inner = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 8, 31, 11, 0, 0, TimeSpan.Zero));

        // Outer is removed out of order; stack now contains only inner
        outer.Dispose();
        var stackSnapshot = GetRawAmbientStack();

        // Disposing outer a second time: outer's ID is no longer anywhere in the stack.
        // If found is false (correct), if (found) is skipped and stack reference remains intact.
        // If found is mutated to true, a new ImmutableStack instance is constructed and assigned.
        outer.Dispose();
        var stackAfterSecondDispose = GetRawAmbientStack();

        stackAfterSecondDispose.Should().BeSameAs(stackSnapshot);

        inner.Dispose();
        GetRawAmbientStack().Should().BeNull();
    }

    private static object? GetRawAmbientStack()
    {
        var field = typeof(OperationTimeContext).GetField("_currentStack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var asyncLocal = field?.GetValue(null);
        var valueProp = asyncLocal?.GetType().GetProperty("Value");
        return valueProp?.GetValue(asyncLocal);
    }

    [Fact]
    public void Reset_WhenScopesActive_ClearsAmbientStack()
    {
        var timestamp = new DateTimeOffset(2026, 8, 31, 12, 0, 0, TimeSpan.Zero);
        using (OperationTimeContext.BeginScope(timestamp))
        {
            OperationTimeContext.Current.Should().Be(timestamp);
            OperationTimeContext.Reset();
            OperationTimeContext.Current.Should().BeNull();
        }
    }

    [Fact]
    public void BeginScope_OutOfOrderDisposal_OuterBeforeInner_MaintainsInnerUntilDisposed()
    {
        var outerTime = new DateTimeOffset(2026, 8, 31, 10, 0, 0, TimeSpan.Zero);
        var innerTime = new DateTimeOffset(2026, 8, 31, 11, 0, 0, TimeSpan.Zero);

        var outerScope = OperationTimeContext.BeginScope(outerTime);
        var innerScope = OperationTimeContext.BeginScope(innerTime);

        OperationTimeContext.Current.Should().Be(innerTime);

        // Disposing outer while inner is still active (out of order)
        outerScope.Dispose();

        // Inner should still be the active scope
        OperationTimeContext.Current.Should().Be(innerTime);

        // Now disposing inner should leave stack empty because outer was already filtered out
        innerScope.Dispose();
        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void BeginScope_OutOfOrderDisposal_MiddleScope_PreservesRemainingScopes()
    {
        var time1 = new DateTimeOffset(2026, 8, 31, 10, 0, 0, TimeSpan.Zero);
        var time2 = new DateTimeOffset(2026, 8, 31, 11, 0, 0, TimeSpan.Zero);
        var time3 = new DateTimeOffset(2026, 8, 31, 12, 0, 0, TimeSpan.Zero);

        var scope1 = OperationTimeContext.BeginScope(time1);
        var scope2 = OperationTimeContext.BeginScope(time2);
        var scope3 = OperationTimeContext.BeginScope(time3);

        OperationTimeContext.Current.Should().Be(time3);

        // Dispose middle scope (scope2)
        scope2.Dispose();
        scope2.Dispose(); // Idempotent when out of order

        // Active scope is still scope3
        OperationTimeContext.Current.Should().Be(time3);

        // Dispose top scope (scope3) -> stack should revert directly to scope1
        scope3.Dispose();
        OperationTimeContext.Current.Should().Be(time1);

        // Dispose bottom scope (scope1) -> stack should be empty
        scope1.Dispose();
        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public void Dispose_AfterResetAndPushUnrelatedScope_DoesNotCorruptUnrelatedStack()
    {
        OperationTimeContext.Reset();
        var staleOuter = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 8, 31, 9, 0, 0, TimeSpan.Zero));
        OperationTimeContext.Reset();

        var freshTime = new DateTimeOffset(2026, 9, 1, 14, 0, 0, TimeSpan.Zero);
        using (OperationTimeContext.BeginScope(freshTime))
        {
            var stackBefore = GetRawAmbientStack();
            staleOuter.Dispose(); // found == false branch: staleOuter ID is absent from fresh stack
            var stackAfter = GetRawAmbientStack();

            stackAfter.Should().BeSameAs(stackBefore);
            OperationTimeContext.Current.Should().Be(freshTime);
        }

        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public async Task Dispose_ConcurrentDoubleDispose_IsThreadSafeAndIdempotent()
    {
        OperationTimeContext.Reset();
        var outerTime = new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);
        var innerTime = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

        using var outer = OperationTimeContext.BeginScope(outerTime);
        var inner = OperationTimeContext.BeginScope(innerTime);

        const int contenders = 8;
        using var ready = new CountdownEvent(contenders);
        using var go = new ManualResetEventSlim(false);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        int poppedToOuterCount = 0;

        var tasks = Enumerable.Range(0, contenders).Select(_ => Task.Factory.StartNew(() =>
        {
            ready.Signal();
            go.Wait(cts.Token);
            inner.Dispose();
            if (OperationTimeContext.Current == outerTime)
            {
                Interlocked.Increment(ref poppedToOuterCount);
            }
        }, cts.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        ready.Wait(cts.Token);
        go.Set();
        await Task.WhenAll(tasks);

        // Exactly one contender wins Interlocked.Exchange and pops its inherited AsyncLocal branch.
        poppedToOuterCount.Should().Be(1);
        inner.Dispose();
        OperationTimeContext.Reset();
    }

    [Fact]
    public async Task BeginScope_UnderParallelAsyncTasks_IsolatesAsyncLocalTimestamps()
    {
        OperationTimeContext.Reset();
        var baseTime = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        const int workers = 24;
        using var ready = new CountdownEvent(workers);
        using var go = new ManualResetEventSlim(false);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var tasks = Enumerable.Range(1, workers).Select(idx => Task.Factory.StartNew(async () =>
        {
            var expected = baseTime.AddMinutes(idx);
            using (OperationTimeContext.BeginScope(expected))
            {
                ready.Signal();
                go.Wait(cts.Token);
                await Task.Yield();
                OperationTimeContext.Current.Should().Be(expected);
                OperationTimeContext.CurrentOrUtcNow().Should().Be(expected);
            }

            OperationTimeContext.Current.Should().BeNull();
        }, cts.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()).ToArray();

        ready.Wait(cts.Token);
        go.Set();
        await Task.WhenAll(tasks);

        OperationTimeContext.Current.Should().BeNull();
    }

    [Property]
    public Property BeginScope_WithArbitraryValidTimestamp_PreservesAndRestoresAmbientTime(DateTimeOffset timestamp)
    {
        if (timestamp == default)
            return false.When(false);

        OperationTimeContext.Reset();
        DateTimeOffset? inside;
        using (OperationTimeContext.BeginScope(timestamp))
        {
            inside = OperationTimeContext.Current;
        }

        return (inside == timestamp && OperationTimeContext.Current is null).ToProperty();
    }
}
