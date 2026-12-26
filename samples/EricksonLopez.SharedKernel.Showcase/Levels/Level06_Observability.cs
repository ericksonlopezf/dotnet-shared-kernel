// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel.OpenTelemetry;
using EricksonLopez.SharedKernel.Sample.Data;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;
using global::OpenTelemetry;
using global::OpenTelemetry.Metrics;
using global::OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;

public sealed class Level06_Observability : ILevel
{
    public int Number => 6;
    public string Title => "Observability & OpenTelemetry Instrumentation";

    public async ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("  Configuring OpenTelemetry Tracer & Meter for EricksonLopez.SharedKernel...");

        var customerId = CustomerId.Create(Guid.CreateVersion7());
        var orderId = OrderId.Create(Guid.CreateVersion7());

        var exportedActivities = new List<Activity>();
        using var tracerProvider = Sdk.CreateTracerProviderBuilder()
            .AddSharedKernelInstrumentation()
            .AddInMemoryExporter(exportedActivities)
            .Build();

        var underlyingDispatcher = new DelegateDomainEventDispatcher(events =>
        {
            Console.WriteLine($"    [Underlying Dispatcher] Executing business dispatch for {events.Count} event(s)...");
            return ValueTask.CompletedTask;
        });

        var otelDispatcher = new OpenTelemetryDomainEventDispatcher(underlyingDispatcher);

        var otelSampleEvents = new List<IDomainEvent>
        {
            new CustomerRegisteredEvent(customerId, "Telemetry Customer", "telemetry@example.com"),
            new OrderCreatedEvent(orderId, customerId)
        };

        Console.WriteLine("  Dispatching domain events through OpenTelemetryDomainEventDispatcher...");
        await otelDispatcher.DispatchAsync(otelSampleEvents);

        tracerProvider?.ForceFlush();
        Console.WriteLine($"  Captured OpenTelemetry Spans: {exportedActivities.Count}");
        foreach (var activity in exportedActivities)
        {
            Console.WriteLine($"    Span: '{activity.DisplayName}' [Status: {activity.Status}]");
            foreach (var tag in activity.TagObjects)
            {
                Console.WriteLine($"      Tag: {tag.Key} = {tag.Value}");
            }
        }
        Console.WriteLine();

        // ── 6b: AddSharedKernelInstrumentation(MeterProviderBuilder) — Meter overload ────
        Console.WriteLine("  [6b] AddSharedKernelInstrumentation(MeterProviderBuilder) — Meter registration overload:");
        using var meterProvider = Sdk.CreateMeterProviderBuilder()
            .AddSharedKernelInstrumentation()
            .Build();
        Console.WriteLine($"    MeterProvider configured with meter '{SharedKernelInstrumentation.ActivitySourceName}' ✓");
        Console.WriteLine();

        // ── 6c: SharedKernelInstrumentation — static constants and instrumentation members ──
        Console.WriteLine("  [6c] SharedKernelInstrumentation — Static constants, sources, and semantic attributes:");
        Console.WriteLine($"    ActivitySourceName          : \"{SharedKernelInstrumentation.ActivitySourceName}\"");
        Console.WriteLine($"    Version                     : \"{SharedKernelInstrumentation.Version}\"");
        Console.WriteLine($"    ActivitySource.Name         : \"{SharedKernelInstrumentation.ActivitySource.Name}\"");
        Console.WriteLine($"    Meter.Name                  : \"{SharedKernelInstrumentation.Meter.Name}\"");
        Console.WriteLine();
        Console.WriteLine("    Semantic attribute keys (OpenTelemetry semantic conventions):");
        Console.WriteLine($"    Attributes.EventId          : \"{SharedKernelInstrumentation.Attributes.EventId}\"");
        Console.WriteLine($"    Attributes.EventType        : \"{SharedKernelInstrumentation.Attributes.EventType}\"");
        Console.WriteLine($"    Attributes.OccurredAt       : \"{SharedKernelInstrumentation.Attributes.OccurredAt}\"");
        Console.WriteLine();
        Console.WriteLine("    Metrics instruments:");
        Console.WriteLine($"    DispatchedEventsCounter.Name: \"{SharedKernelInstrumentation.DispatchedEventsCounter.Name}\"");
        Console.WriteLine($"    DispatchDurationHistogram.Name: \"{SharedKernelInstrumentation.DispatchDurationHistogram.Name}\"");
        Console.WriteLine();
    }
}
