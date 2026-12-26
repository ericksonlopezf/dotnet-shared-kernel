# Bounded Context & Layer Boundaries (`v5.0.0`)

---

## 1. Domain vs Infrastructure Segregation

```mermaid
classDiagram
    class DomainLayer {
        +Entity~TId~
        +AggregateRoot~TId~
        +DomainEvent
        +IEntityId~TSelf~
        +IHasDomainEvents
    }
    class ApplicationLayer {
        +IDomainEventDispatcher
        +DomainCommandsAndHandlers
    }
    class InfrastructureLayer {
        +DomainEventsInterceptor
        +StrongIdValueConverter
        +DapperStrongIdRegistry
        +StrongIdJsonConverterFactory
    }

    DomainLayer <|-- ApplicationLayer
    ApplicationLayer <|-- InfrastructureLayer
```

- **Domain Layer**: Isolated from database connections, ORM contexts, and JSON serializer options (`EricksonLopez.SharedKernel` depends only on .NET BCL + Tier-0 `EricksonLopez.Events.Contracts 3.0.0`).
- **Application Layer**: Uses `IDomainEventDispatcher` and application-specific repository/unit-of-work ports (not provided by `SharedKernel`, per `ADR-018` / `ADR-019`).
- **Infrastructure Layer**: Implements adapters using `.EntityFrameworkCore`, `.Dapper`, `.Json`, and `.OpenTelemetry`.
