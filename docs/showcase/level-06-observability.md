# Level 06 — Observability & OpenTelemetry Instrumentation (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level06_Observability.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level06_Observability.cs)

---

## Scenarios Demonstrated

1. **Distributed Tracing (`TracerProviderBuilder.AddSharedKernelInstrumentation`)**:
   - Registers `SharedKernelInstrumentation.ActivitySourceName` (`"EricksonLopez.SharedKernel"`).
   - Wraps `IDomainEventDispatcher` with `OpenTelemetryDomainEventDispatcher`, creating a `DomainEvents.DispatchBatch` parent span and per-event `DomainEvent <Type>` child spans tagged with `domain_event.id`, `domain_event.type`, and `domain_event.occurred_at`.
2. **Metrics Instrumentation (`MeterProviderBuilder.AddSharedKernelInstrumentation`)**:
   - Registers `SharedKernelInstrumentation.Meter`, `DispatchedEventsCounter` (`domain_events.dispatched`), and `DispatchDurationHistogram` (`domain_events.dispatch_duration`).
3. **Semantic Constants & Attribute Keys**:
   - Exposes `SharedKernelInstrumentation.ActivitySourceName`, `Version` (`"5.0.0"`), and `Attributes.*` (`EventId`, `EventType`, `OccurredAt`, `TenantId`).
