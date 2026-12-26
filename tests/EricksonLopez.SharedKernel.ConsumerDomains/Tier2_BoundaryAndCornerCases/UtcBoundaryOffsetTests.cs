// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier2_BoundaryAndCornerCases;

public sealed class UtcBoundaryOffsetTests
{
    private sealed record UtcTestEvent : DomainEvent
    {
        public UtcTestEvent(EventId id, DateTimeOffset occurredAt) : base(id, occurredAt) { }
        public UtcTestEvent(Guid id, DateTimeOffset occurredOn) : base(id, occurredOn) { }
        public UtcTestEvent() : base() { }
    }

    [Fact]
    public void DomainEvent_NonZeroPositiveOffset_ThrowsArgumentException()
    {
        var id = EventId.New();
        var positiveOffsetTime = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.FromHours(5)); // +05:00

        var act = () => new UtcTestEvent(id, positiveOffsetTime);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*must be UTC*");
    }

    [Fact]
    public void DomainEvent_GuidConstructor_NonZeroOffset_ThrowsArgumentException()
    {
        var id = Guid.NewGuid();
        var positiveOffsetTime = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.FromHours(4));

        var act = () => new UtcTestEvent(id, positiveOffsetTime);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*must be UTC*");
    }

    [Fact]
    public void DomainEvent_NonZeroNegativeOffset_ThrowsArgumentException()
    {
        var id = EventId.New();
        var negativeOffsetTime = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(-8)); // -08:00

        var act = () => new UtcTestEvent(id, negativeOffsetTime);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*must be UTC*");
    }

    [Fact]
    public void DomainEvent_DefaultTimestamp_ThrowsArgumentException()
    {
        var id = EventId.New();
        var defaultTime = default(DateTimeOffset);

        var act = () => new UtcTestEvent(id, defaultTime);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void OperationTimeContext_InputWithVariousOffsets_AlwaysEmitsStrictUtcOffsetZero()
    {
        var offsets = new[]
        {
            TimeSpan.FromHours(1),
            TimeSpan.FromHours(-5),
            TimeSpan.FromMinutes(330), // IST (+05:30)
            TimeSpan.FromMinutes(-210) // NST (-03:30)
        };

        foreach (var offset in offsets)
        {
            var localTime = new DateTimeOffset(2026, 4, 10, 15, 0, 0, offset);
            using (OperationTimeContext.BeginScope(localTime))
            {
                var current = OperationTimeContext.CurrentOrUtcNow();
                current.Offset.Should().Be(TimeSpan.Zero);
                current.Should().Be(localTime.ToUniversalTime());

                var evt = new UtcTestEvent();
                evt.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
                evt.OccurredAt.Should().Be(localTime.ToUniversalTime());
            }
        }
    }

    [Fact]
    public void DomainEvent_WithSubMillisecondUtcTimestamp_PreservesPrecision()
    {
        var highPrecisionTime = new DateTimeOffset(2026, 10, 31, 12, 0, 0, 123, TimeSpan.Zero)
            .AddTicks(4567);

        var id = EventId.New();
        var evt = new UtcTestEvent(id, highPrecisionTime);

        evt.OccurredAt.Ticks.Should().Be(highPrecisionTime.Ticks);
        evt.OccurredAt.Millisecond.Should().Be(123);
        evt.OccurredAt.Microsecond.Should().Be(456);
    }

    [Fact]
    public void OperationTimeContext_LeapYearBoundary_PreservesCalendarAccuracy()
    {
        var leapDay = new DateTimeOffset(2028, 2, 29, 23, 59, 59, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(leapDay))
        {
            OperationTimeContext.CurrentOrUtcNow().Day.Should().Be(29);
            OperationTimeContext.CurrentOrUtcNow().Month.Should().Be(2);
            OperationTimeContext.CurrentOrUtcNow().Year.Should().Be(2028);

            var evt = new UtcTestEvent();
            evt.OccurredAt.Should().Be(leapDay);
        }
    }
}
