# Level 10 — Enterprise Architecture & Multi-Bounded Contexts (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level10_EnterpriseArchitecture.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level10_EnterpriseArchitecture.cs)

---

## Scenarios Demonstrated

- **Autonomous Bounded Context References**:
  - `SalesOrderBoundedContextAggregate` (`AggregateRoot<OrderId>`) references an Inventory concept strictly by its strongly-typed identifier (`CustomerReferenceCode`), never holding direct object graph references across bounded contexts.
  - Preserves transactional independence and clear aggregate ownership across distributed services.
