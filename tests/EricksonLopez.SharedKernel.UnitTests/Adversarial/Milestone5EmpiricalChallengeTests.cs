// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

#pragma warning disable CA1806 // Ignore results of actions throwing expected exceptions

namespace EricksonLopez.SharedKernel.UnitTests.Adversarial;

/// <summary>
/// Authoritative Adversarial Empirical Challenge Suite for Milestone 5 Phase 2:
/// 1. Entity equality transitivity, symmetry, null comparisons, and hash collisions in dictionaries/sets.
/// 2. AggregateRoot event drain concurrency, thread races during DrainDomainEvents() and RequeueDomainEvents().
/// 3. DomainEvent timestamp precision, leap boundary conditions, and extreme timezone offsets.
/// 4. Ambient OperationTimeContext async bleed across Task.Run execution context boundaries.
/// 5. Persistence metadata concurrent extraction and delegate fallback integrity.
/// </summary>
public sealed class Milestone5EmpiricalChallengeTests
{
    #region Test Fixtures & Types

    // Fixture for Hash Collision attack: two different values with the EXACT same hash code (42)
    private readonly record struct CollidingId(int Value) : IEquatable<CollidingId>
    {
        public bool Equals(CollidingId other) => Value == other.Value;
        public override int GetHashCode() => 42; // Intentionally forces 100% hash collision in any bucket
    }

    private sealed class CollidingEntity(CollidingId id) : Entity<CollidingId>(id)
    {
        public string Payload { get; set; } = string.Empty;
    }

    private sealed class EntityA(Guid id) : Entity<Guid>(id);
    private sealed class EntityB(Guid id) : Entity<Guid>(id);

    private sealed class TestStringEntity(string id) : Entity<string>(id);

    private sealed record TestAdversarialEvent : DomainEvent
    {
        public string Name { get; init; } = string.Empty;
        public int Sequence { get; init; }

        public TestAdversarialEvent() : base() { }

        public TestAdversarialEvent(EventId id, DateTimeOffset occurredAt, string name, int sequence)
            : base(id, occurredAt)
        {
            Name = name;
            Sequence = sequence;
        }
    }

    private sealed class TestChallengeAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        private readonly object _syncLock = new();

        public void Emit(string name, int seq)
        {
            RaiseDomainEvent(new TestAdversarialEvent(EventId.New(), DateTimeOffset.UtcNow, name, seq));
        }

        public void EmitSynchronized(string name, int seq)
        {
            lock (_syncLock)
            {
                RaiseDomainEvent(new TestAdversarialEvent(EventId.New(), DateTimeOffset.UtcNow, name, seq));
            }
        }
    }

    #endregion

    // VECTOR 1: Entity Equality, Symmetry, Transitivity, & Hash Collisions

    [Fact]
    public void Vector1_HashCollisions_InDictionaryAndHashSet_ResolveCorrectlyWithoutDataLoss()
    {
        // Attack: Create multiple distinct entities whose IDs produce identical hash codes (hash collision).
        // Standard hash-table algorithms must use Equals() to differentiate entries in the same bucket.
        var id1 = new CollidingId(100);
        var id2 = new CollidingId(200);
        var id3 = new CollidingId(300);

        id1.GetHashCode().Should().Be(id2.GetHashCode(), because: "CollidingId forces identical hash codes.");

        var e1 = new CollidingEntity(id1) { Payload = "Alpha" };
        var e2 = new CollidingEntity(id2) { Payload = "Beta" };
        var e3 = new CollidingEntity(id3) { Payload = "Gamma" };
        var e1Duplicate = new CollidingEntity(id1) { Payload = "Alpha Duplicate" };

        // Test HashSet behavior
        var set = new HashSet<CollidingEntity> { e1, e2, e3 };

        set.Count.Should().Be(3, because: "Hash collisions must not overwrite distinct entities.");
        set.Contains(e1).Should().BeTrue();
        set.Contains(e2).Should().BeTrue();
        set.Contains(e3).Should().BeTrue();
        set.Contains(e1Duplicate).Should().BeTrue();

        // Adding duplicate identity should be rejected
        set.Add(e1Duplicate).Should().BeFalse();
        set.Count.Should().Be(3);

        // Test Dictionary behavior
        var dict = new Dictionary<CollidingEntity, string>
        {
            [e1] = "Value1",
            [e2] = "Value2",
            [e3] = "Value3"
        };

        dict.Count.Should().Be(3);
        dict[e1].Should().Be("Value1");
        dict[e2].Should().Be("Value2");
        dict[e3].Should().Be("Value3");
        dict[e1Duplicate].Should().Be("Value1");

        // Removal must not corrupt other colliding keys in the bucket
        set.Remove(e2).Should().BeTrue();
        set.Count.Should().Be(2);
        set.Contains(e1).Should().BeTrue();
        set.Contains(e3).Should().BeTrue();
        set.Contains(e2).Should().BeFalse();
    }

    [Fact]
    public void Vector1_MathematicalSymmetry_HoldsAcrossAllCombinations()
    {
        var sharedId = Guid.NewGuid();
        var differentId = Guid.NewGuid();

        var a1 = new EntityA(sharedId);
        var a2 = new EntityA(sharedId);
        var aDiff = new EntityA(differentId);
        var b1 = new EntityB(sharedId);

        // Identical entities
        (a1.Equals(a2)).Should().Be(a2.Equals(a1));
        ((a1 == a2)).Should().Be(a2 == a1);

        // Different ID, same type
        (a1.Equals(aDiff)).Should().Be(aDiff.Equals(a1));
        ((a1 == aDiff)).Should().Be(aDiff == a1);

        // Same ID, different concrete types (cross-hierarchy)
        (a1.Equals(b1)).Should().Be(b1.Equals(a1));
        (a1.Equals(b1)).Should().BeFalse();
        (b1.Equals(a1)).Should().BeFalse();
        ((a1 == b1)).Should().Be(b1 == a1);
        ((a1 == b1)).Should().BeFalse();

        // Null symmetry
        EntityA? nullA = null;
        (a1.Equals(nullA)).Should().BeFalse();
        ((a1 == nullA)).Should().Be(nullA == a1);
        ((a1 == nullA)).Should().BeFalse();
    }

    [Fact]
    public void Vector1_MathematicalTransitivity_HoldsAcrossEntityChains()
    {
        var sharedId = Guid.NewGuid();
        var e1 = new EntityA(sharedId);
        var e2 = new EntityA(sharedId);
        var e3 = new EntityA(sharedId);

        // If e1 == e2 and e2 == e3, then e1 == e3
        e1.Equals(e2).Should().BeTrue();
        e2.Equals(e3).Should().BeTrue();
        e1.Equals(e3).Should().BeTrue();

        (e1 == e2).Should().BeTrue();
        (e2 == e3).Should().BeTrue();
        (e1 == e3).Should().BeTrue();
    }

    [Fact]
    public void Vector1_DefensiveNullAndCharacterInjection_RejectionIsRigorous()
    {
        // Null character injection in various positions
        Action actPrefix = () => { _ = new TestStringEntity("\0order123"); };
        actPrefix.Should().Throw<ArgumentException>().WithMessage("*cannot contain null characters*");

        Action actInfix = () => { _ = new TestStringEntity("order\0_malicious"); };
        actInfix.Should().Throw<ArgumentException>().WithMessage("*cannot contain null characters*");

        Action actSuffix = () => { _ = new TestStringEntity("order123\0"); };
        actSuffix.Should().Throw<ArgumentException>().WithMessage("*cannot contain null characters*");

        // Unicode whitespace variants
        Action actTabs = () => { _ = new TestStringEntity("\t\r\n"); };
        actTabs.Should().Throw<ArgumentException>().WithMessage("*cannot be empty or whitespace*");

        // Valid large key should succeed
        var largeKey = "ID_" + new string('X', 32768);
        var entity = new TestStringEntity(largeKey);
        entity.Id.Should().Be(largeKey);
    }

    // VECTOR 2: AggregateRoot Concurrency & Requeue Integrity

    [Fact]
    public async Task Vector2_HighConcurrencyDrainMassiveRace_ZeroLossOrDuplication()
    {
        var aggregate = new TestChallengeAggregate(Guid.NewGuid());
        const int totalEvents = 2000;

        for (int i = 0; i < totalEvents; i++)
        {
            aggregate.Emit("OrderPlaced", i);
        }

        aggregate.PendingDomainEventsCount.Should().Be(totalEvents);

        // Attack: 50 concurrent threads race to call DrainDomainEvents() simultaneously
        const int threads = 50;
        var startSignal = new ManualResetEventSlim(false);
        var collectedBatches = new ConcurrentBag<IReadOnlyList<IDomainEvent>>();

        var tasks = Enumerable.Range(0, threads).Select(_ => Task.Run(() =>
        {
            startSignal.Wait();
            var batch = aggregate.DrainDomainEvents();
            collectedBatches.Add(batch);
        })).ToArray();

        startSignal.Set();
        await Task.WhenAll(tasks);

        // Verification: Exactly one thread must have detached the 2,000 events; all other 49 threads received 0 events
        var populatedBatches = collectedBatches.Where(b => b.Count > 0).ToList();
        populatedBatches.Should().ContainSingle(because: "Atomic Interlocked.Exchange guarantees single-consumer detachment.");
        populatedBatches[0].Count.Should().Be(totalEvents);

        var emptyBatches = collectedBatches.Where(b => b.Count == 0).ToList();
        emptyBatches.Count.Should().Be(threads - 1);

        // Subsequent drain is immediately empty
        aggregate.DrainDomainEvents().Should().BeEmpty();
        aggregate.PendingDomainEventsCount.Should().Be(0);
    }

    [Fact]
    public void Vector2_RequeueMassiveBatch_MaintainsChronologicalCausality()
    {
        var aggregate = new TestChallengeAggregate(Guid.NewGuid());

        // Cycle 1: Emit 1,000 events and drain them
        for (int i = 0; i < 1000; i++)
        {
            aggregate.Emit("InitialEvent", i);
        }
        var firstBatch = aggregate.DrainDomainEvents();
        firstBatch.Count.Should().Be(1000);

        // Cycle 2: Aggregate emits 500 new events during ongoing transaction
        for (int i = 1000; i < 1500; i++)
        {
            aggregate.Emit("SubsequentEvent", i);
        }
        aggregate.PendingDomainEventsCount.Should().Be(500);

        // Act: Persistence transaction rolls back -> Requeue the 1,000 initial events
        aggregate.RequeueDomainEvents(firstBatch);

        // Invariant: Total count is now 1,500
        aggregate.PendingDomainEventsCount.Should().Be(1500);

        // Invariant: Chronological order must place requeued events FIRST, followed by subsequent events
        var finalBatch = aggregate.DrainDomainEvents();
        finalBatch.Count.Should().Be(1500);

        for (int i = 0; i < 1000; i++)
        {
            var evt = (TestAdversarialEvent)finalBatch[i];
            evt.Name.Should().Be("InitialEvent");
            evt.Sequence.Should().Be(i);
        }

        for (int i = 1000; i < 1500; i++)
        {
            var evt = (TestAdversarialEvent)finalBatch[i];
            evt.Name.Should().Be("SubsequentEvent");
            evt.Sequence.Should().Be(i);
        }
    }

    [Fact]
    public void Vector2_Requeue_DefensiveRejectionOfDuplicatesAndNulls()
    {
        var aggregate = new TestChallengeAggregate(Guid.NewGuid());
        var validEvt = new TestAdversarialEvent(EventId.New(), DateTimeOffset.UtcNow, "Valid", 1);

        // Rejection of null collection
        Action actNullColl = () => aggregate.RequeueDomainEvents(null!);
        actNullColl.Should().Throw<ArgumentNullException>();

        // Rejection of collection containing null item
        Action actNullItem = () => aggregate.RequeueDomainEvents([validEvt, null!]);
        actNullItem.Should().Throw<ArgumentException>().WithMessage("*cannot contain null elements*");

        // Rejection of duplicates within incoming batch
        Action actDuplicateIncoming = () => aggregate.RequeueDomainEvents([validEvt, validEvt]);
        actDuplicateIncoming.Should().Throw<ArgumentException>().WithMessage("*contains duplicate events*");

        // Rejection of duplicate against existing state in aggregate
        aggregate.RequeueDomainEvents([validEvt]);
        Action actDuplicateExisting = () => aggregate.RequeueDomainEvents([validEvt]);
        actDuplicateExisting.Should().Throw<ArgumentException>().WithMessage("*already exists in the aggregate*");
    }

    // VECTOR 3: DomainEvent Timestamp Precision, Leap Boundaries, & UTC Offsets

    [Theory]
    [InlineData(14, 0)]    // +14:00 (Kiribati Line Islands)
    [InlineData(-12, 0)]   // -12:00 (Baker Island)
    [InlineData(5, 30)]    // +05:30 (India Standard Time)
    [InlineData(5, 45)]    // +05:45 (Nepal Standard Time)
    [InlineData(-3, -30)]  // -03:30 (Newfoundland)
    [InlineData(12, 45)]   // +12:45 (Chatham Islands)
    [InlineData(1, 0)]     // +01:00 (CET)
    [InlineData(-8, 0)]    // -08:00 (PST)
    public void Vector3_DomainEvent_RejectsAllNonZeroUtcOffsets(int hours, int minutes)
    {
        var offset = new TimeSpan(hours, minutes, 0);
        var timestampWithOffset = new DateTimeOffset(2026, 10, 31, 12, 0, 0, offset);

        Action act = () => { _ = new TestAdversarialEvent(EventId.New(), timestampWithOffset, "OffsetTest", 1); };
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Domain event timestamp must be UTC (Offset must be zero)*");
    }

    [Fact]
    public void Vector3_DomainEvent_RejectsMinimumValidBclNonZeroOffset()
    {
        // Smallest non-zero offset allowed by the .NET BCL DateTimeOffset struct is 1 minute (60 seconds)
        var minOffset = TimeSpan.FromMinutes(1);
        var time = new DateTimeOffset(2026, 10, 31, 12, 0, 0, minOffset);

        Action act = () => { _ = new TestAdversarialEvent(EventId.New(), time, "MinOffset", 1); };
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Domain event timestamp must be UTC (Offset must be zero)*");
    }

    [Fact]
    public void Vector3_DomainEvent_PreservesFullTickPrecisionAndBoundaryValues()
    {
        // Single-tick resolution test (100-nanosecond precision)
        var tickPreciseTime = new DateTimeOffset(2026, 10, 31, 14, 30, 0, TimeSpan.Zero).AddTicks(9876543);
        var evt = new TestAdversarialEvent(EventId.New(), tickPreciseTime, "TickPrecision", 1);

        evt.OccurredAt.Ticks.Should().Be(tickPreciseTime.Ticks);

        // Leap Year February 29
        var leapTime = new DateTimeOffset(2028, 2, 29, 23, 59, 59, 999, TimeSpan.Zero).AddTicks(9999);
        var leapEvt = new TestAdversarialEvent(EventId.New(), leapTime, "LeapYear", 2);
        leapEvt.OccurredAt.Day.Should().Be(29);
        leapEvt.OccurredAt.Month.Should().Be(2);
        leapEvt.OccurredAt.Year.Should().Be(2028);
        leapEvt.OccurredAt.Ticks.Should().Be(leapTime.Ticks);

        // DateTimeOffset.MaxValue UTC boundary
        var maxTime = DateTimeOffset.MaxValue.ToUniversalTime();
        var maxEvt = new TestAdversarialEvent(EventId.New(), maxTime, "MaxTime", 3);
        maxEvt.OccurredAt.Should().Be(maxTime);

        // DateTimeOffset.MinValue is default and must be rejected
        Action actMin = () => { _ = new TestAdversarialEvent(EventId.New(), default, "MinTime", 4); };
        actMin.Should().Throw<ArgumentException>()
            .WithMessage("*Domain event timestamp cannot be default*");
    }

    [Fact]
    public void Vector3_DomainEventIdentityEqualityComparer_StrictIdComparison()
    {
        var id = EventId.New();
        var time1 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var time2 = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var evt1 = new TestAdversarialEvent(id, time1, "Payload1", 100);
        var evt2 = new TestAdversarialEvent(id, time2, "Payload2", 200); // Same ID, totally different payload & time
        var evtDiffId = new TestAdversarialEvent(EventId.New(), time1, "Payload1", 100); // Diff ID, same payload

        var comparer = DomainEventIdentityEqualityComparer.Instance;

        // Record equality is false (payloads differ)
        (evt1 == evt2).Should().BeFalse();

        // Comparer evaluates as TRUE because IDs match
        comparer.Equals(evt1, evt2).Should().BeTrue();
        comparer.GetHashCode(evt1).Should().Be(comparer.GetHashCode(evt2));

        // Different ID evaluates as FALSE even if payload matches
        comparer.Equals(evt1, evtDiffId).Should().BeFalse();

        // Null comparisons
        comparer.Equals(null, null).Should().BeTrue();
        comparer.Equals(evt1, null).Should().BeFalse();
        comparer.Equals(null, evt1).Should().BeFalse();

        Action actNullHash = () => comparer.GetHashCode((IDomainEvent)null!);
        actNullHash.Should().Throw<ArgumentNullException>();
    }

    // VECTOR 4: Ambient OperationTimeContext Async Bleed & Task.Run Isolation

    [Fact]
    public async Task Vector4_ChildTaskScope_DoesNotBleedBackToParentTask()
    {
        // Parent task has no scope
        OperationTimeContext.Reset();
        OperationTimeContext.Current.Should().BeNull();

        var childTimestamp = new DateTimeOffset(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);

        await Task.Run(async () =>
        {
            // Inside child task, set scope
            using (OperationTimeContext.BeginScope(childTimestamp))
            {
                OperationTimeContext.Current.Should().Be(childTimestamp);
                await Task.Delay(20);
            }
        });

        // Invariant: Parent task execution context was completely untouched
        OperationTimeContext.Current.Should().BeNull();
    }

    [Fact]
    public async Task Vector4_UnawaitedTaskRun_PreservesCapturedExecutionSnapshot()
    {
        var parentTimestamp = new DateTimeOffset(2026, 9, 15, 10, 0, 0, TimeSpan.Zero);
        var taskReady = new TaskCompletionSource<bool>();
        var taskObservedTime = DateTimeOffset.MinValue;

        using (OperationTimeContext.BeginScope(parentTimestamp))
        {
            OperationTimeContext.Current.Should().Be(parentTimestamp);

            // Spawn unawaited background task capturing execution context
            _ = Task.Run(async () =>
            {
                await Task.Delay(30); // Allow parent to dispose scope before reading
                taskObservedTime = OperationTimeContext.CurrentOrUtcNow();
                taskReady.SetResult(true);
            });
        }

        // Parent disposed scope
        OperationTimeContext.Current.Should().BeNull();

        // Wait for child task to complete
        await taskReady.Task;

        // Invariant: Child task observed the captured snapshot timestamp (it did not corrupt or crash)
        taskObservedTime.Should().Be(parentTimestamp);
    }

    [Fact]
    public async Task Vector4_MassiveParallelScoping_ZeroCrossTaskPollution()
    {
        const int concurrentTasks = 80;
        var tasks = new Task[concurrentTasks];
        var validationResults = new ConcurrentBag<bool>();

        for (int i = 0; i < concurrentTasks; i++)
        {
            int index = i;
            var uniqueTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddHours(index);

            tasks[i] = Task.Run(async () =>
            {
                using (OperationTimeContext.BeginScope(uniqueTime))
                {
                    await Task.Yield();
                    var observed = OperationTimeContext.Current;
                    if (observed != uniqueTime)
                    {
                        validationResults.Add(false);
                        return;
                    }

                    // Nested scope
                    var nestedTime = uniqueTime.AddMinutes(30);
                    using (OperationTimeContext.BeginScope(nestedTime))
                    {
                        await Task.Delay(5);
                        if (OperationTimeContext.Current != nestedTime)
                        {
                            validationResults.Add(false);
                            return;
                        }
                    }

                    // Resumed outer scope
                    if (OperationTimeContext.Current != uniqueTime)
                    {
                        validationResults.Add(false);
                        return;
                    }
                }

                // Scope disposed
                if (OperationTimeContext.Current != null)
                {
                    validationResults.Add(false);
                    return;
                }

                validationResults.Add(true);
            });
        }

        await Task.WhenAll(tasks);

        validationResults.Count.Should().Be(concurrentTasks);
        validationResults.All(v => v).Should().BeTrue(because: "Zero cross-task bleed must occur across all 80 concurrent tasks.");
    }

    [Theory]
    [InlineData(14, 0)]
    [InlineData(-12, 0)]
    [InlineData(5, 30)]
    [InlineData(-8, 0)]
    public void Vector4_BeginScope_WithNonZeroOffset_AutomaticallyNormalizesToUtc(int hours, int minutes)
    {
        var offset = new TimeSpan(hours, minutes, 0);
        var localTime = new DateTimeOffset(2026, 5, 20, 18, 0, 0, offset);

        using (OperationTimeContext.BeginScope(localTime))
        {
            var ambient = OperationTimeContext.Current;
            ambient.Should().NotBeNull();
            ambient!.Value.Offset.Should().Be(TimeSpan.Zero);
            ambient.Value.Should().Be(localTime.ToUniversalTime());

            // Default DomainEvent constructor succeeds without throwing
            var evt = new TestAdversarialEvent();
            evt.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
            evt.OccurredAt.Should().Be(localTime.ToUniversalTime());
        }
    }

    [Fact]
    public void Vector4_DeepOutOfOrderDisposal_SafelyUnwindsToNull()
    {
        OperationTimeContext.Reset();

        // Push 6 nested scopes
        var s1 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 1, 0, 0, TimeSpan.Zero));
        var s2 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 2, 0, 0, TimeSpan.Zero));
        var s3 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 3, 0, 0, TimeSpan.Zero));
        var s4 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 4, 0, 0, TimeSpan.Zero));
        var s5 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 5, 0, 0, TimeSpan.Zero));
        var s6 = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 6, 0, 0, TimeSpan.Zero));

        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 6, 0, 0, TimeSpan.Zero));

        // Dispose in chaotic out-of-order sequence: s4, s2, s6, s1, s5, s3
        s4.Dispose();
        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 6, 0, 0, TimeSpan.Zero));

        s2.Dispose();
        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 6, 0, 0, TimeSpan.Zero));

        s6.Dispose(); // Top of stack removed -> next available should be s5
        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 5, 0, 0, TimeSpan.Zero));

        s1.Dispose();
        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 5, 0, 0, TimeSpan.Zero));

        s5.Dispose(); // Top of stack removed -> next available should be s3 (since s4 and s2 were removed)
        OperationTimeContext.Current.Should().Be(new DateTimeOffset(2026, 1, 1, 3, 0, 0, TimeSpan.Zero));

        s3.Dispose(); // Final scope removed -> stack must be null
        OperationTimeContext.Current.Should().BeNull();
    }

    // VECTOR 5: Persistence Metadata Thread-Safety & Fallback Accessors

    [Fact]
    public void Vector5_EntityMetadata_ConcurrentColumnLookup_IsThreadSafe()
    {
        var colMeta = new PropertyMetadata(
            ClrName: "Balance",
            ClrType: typeof(decimal),
            ColumnName: "balance",
            DatabaseType: "numeric(18,2)",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: o => 100.50m,
            Setter: null);

        var meta = new EntityMetadata
        {
            ClrType = typeof(Milestone5EmpiricalChallengeTests),
            TableName = "challenges",
            Columns = [colMeta],
            PrimaryKeys = []
        };

        // 50 threads racing to look up the column on uninitialized index
        Parallel.For(0, 50, _ =>
        {
            var col = meta.GetColumn("Balance");
            col.Should().BeSameAs(colMeta);

            meta.TryGetColumn("Balance", out var found).Should().BeTrue();
            found.Should().BeSameAs(colMeta);
        });

        // Non-existent column throws KeyNotFoundException
        Action actNotFound = () => meta.GetColumn("NonExistent");
        actNotFound.Should().Throw<KeyNotFoundException>();

        meta.TryGetColumn("NonExistent", out var notFound).Should().BeFalse();
        notFound.Should().BeNull();
    }

    [Fact]
    public void Vector5_PropertyMetadata_FallbackDelegatesAndNullSetters()
    {
        var target = new CollidingEntity(new CollidingId(1)) { Payload = "Initial" };

        // PropertyMetadata without strongly-typed delegates (forcing reflection-free untyped fallback)
        var propMeta = new PropertyMetadata(
            ClrName: nameof(CollidingEntity.Payload),
            ClrType: typeof(string),
            ColumnName: "payload",
            DatabaseType: "varchar",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: obj => ((CollidingEntity)obj).Payload,
            Setter: (obj, val) => ((CollidingEntity)obj).Payload = (string)val!)
        {
            StronglyTypedGetter = null,
            StronglyTypedSetter = null
        };

        // Fallback GetValue
        var val = propMeta.GetValue<CollidingEntity, string>(target);
        val.Should().Be("Initial");

        // Fallback SetValue
        propMeta.SetValue(target, "Updated");
        target.Payload.Should().Be("Updated");

        // Read-only PropertyMetadata (Setter is null)
        var readOnlyProp = new PropertyMetadata(
            ClrName: nameof(CollidingEntity.Id),
            ClrType: typeof(CollidingId),
            ColumnName: "id",
            DatabaseType: "int",
            IsKey: true,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: obj => ((CollidingEntity)obj).Id,
            Setter: null);

        // Invoking SetValue on read-only prop should not throw NullReferenceException
        Action actReadOnlySet = () => readOnlyProp.SetValue(target, new CollidingId(999));
        actReadOnlySet.Should().NotThrow();
    }
}
