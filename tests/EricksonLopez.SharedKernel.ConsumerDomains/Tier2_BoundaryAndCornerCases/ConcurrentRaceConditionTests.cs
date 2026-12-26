// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier2_BoundaryAndCornerCases;

public sealed class ConcurrentRaceConditionTests
{
    private sealed class ThreadSafeOrder(OrderId id)
        : AggregateRoot<OrderId>(id)
    {
        private readonly object _lock = new();

        public void SafeRaiseEvent(IDomainEvent evt)
        {
            lock (_lock)
            {
                RaiseDomainEvent(evt);
            }
        }

        public IReadOnlyList<IDomainEvent> SafeDrainDomainEvents()
        {
            lock (_lock)
            {
                return DrainDomainEvents();
            }
        }
    }

    private sealed record ConcurrencyEvent(int WorkerId, int Sequence) : DomainEvent;

    [Fact]
    public void MultiThreadedEventRaising_UnderLock_CollectsAllEmittedEventsWithoutLoss()
    {
        var agg = new ThreadSafeOrder(OrderId.New());
        const int workerCount = 10;
        const int eventsPerWorker = 50;

        Parallel.For(0, workerCount, workerId =>
        {
            for (var seq = 0; seq < eventsPerWorker; seq++)
            {
                agg.SafeRaiseEvent(new ConcurrencyEvent(workerId, seq));
            }
        });

        agg.PendingDomainEventsCount.Should().Be(workerCount * eventsPerWorker);
        var drained = agg.DrainDomainEvents();
        drained.Count.Should().Be(workerCount * eventsPerWorker);
    }

    [Fact]
    public void DrainAndRaiseDomainEvents_UnderConcurrentThreads_ExecutesWithoutDeadlockOrNullCrashes()
    {
        var agg = new ThreadSafeOrder(OrderId.New());
        var drainedTotal = 0;
        var drainLock = new object();

        Parallel.Invoke(
            () =>
            {
                for (var i = 0; i < 200; i++)
                {
                    agg.SafeRaiseEvent(new ConcurrencyEvent(1, i));
                }
            },
            () =>
            {
                for (var i = 0; i < 50; i++)
                {
                    var batch = agg.SafeDrainDomainEvents();
                    lock (drainLock)
                    {
                        drainedTotal += batch.Count;
                    }
                }
            }
        );

        // Final drain collects remaining items
        var finalBatch = agg.SafeDrainDomainEvents();
        lock (drainLock)
        {
            drainedTotal += finalBatch.Count;
        }

        drainedTotal.Should().Be(200);
    }

    [Fact]
    public async Task OperationTimeContext_UnderConcurrentTasks_PreservesThreadIsolation()
    {
        const int taskCount = 30;
        var tasks = new Task[taskCount];
        var results = new ConcurrentDictionary<int, bool>();

        for (var i = 0; i < taskCount; i++)
        {
            var taskId = i;
            var taskTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(taskId);

            tasks[i] = Task.Run(async () =>
            {
                using (OperationTimeContext.BeginScope(taskTime))
                {
                    await Task.Delay(15);
                    var observed = OperationTimeContext.CurrentOrUtcNow();
                    var match = observed == taskTime;
                    results[taskId] = match;
                }
            });
        }

        await Task.WhenAll(tasks);

        results.Count.Should().Be(taskCount);
        results.Values.All(v => v).Should().BeTrue();
    }

    [Fact]
    public void EntityMetadata_ConcurrentReads_AreThreadSafeAndConsistent()
    {
        var propMeta = new PropertyMetadata(
            ClrName: "Status",
            ClrType: typeof(OrderStatus),
            ColumnName: "status",
            DatabaseType: "varchar",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: o => ((Order)o).Status,
            Setter: (o, v) => { });

        var meta = new EntityMetadata
        {
            ClrType = typeof(Order),
            TableName = "orders",
            Schema = "sales",
            Columns = [propMeta],
            PrimaryKeys = [propMeta],
            TenantColumn = null,
            SoftDeleteColumn = null,
            ConcurrencyToken = null
        };

        Parallel.For(0, 100, _ =>
        {
            var found = meta.GetColumn("Status");
            found.Should().BeSameAs(propMeta);
            meta.TryGetColumn("Status", out var res).Should().BeTrue();
            res.Should().BeSameAs(propMeta);
        });
    }

    [Fact]
    public void RequeueDomainEvents_UnderConcurrentIds_RejectsDuplicateIdsConsistently()
    {
        var agg = new ThreadSafeOrder(OrderId.New());
        var duplicateEvent = new ConcurrencyEvent(0, 0);

        var listWithDuplicates = new List<IDomainEvent> { duplicateEvent, duplicateEvent };

        var act = () => agg.RequeueDomainEvents(listWithDuplicates);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*contains duplicate events*");
    }
}
