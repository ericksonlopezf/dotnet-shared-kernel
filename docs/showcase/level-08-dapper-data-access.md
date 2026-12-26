# Level 08 — Data Access & Dapper Type Handlers (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level08_DapperDataAccess.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level08_DapperDataAccess.cs)

---

## Scenarios Demonstrated

1. **Explicit Strong-ID Registration (`DapperStrongIdRegistry.Register<TSelf, TValue>`)**:
   - Registers `OrderId` (`Guid`), `CustomerId` (`Guid`), `CustomerReferenceCode` (`string`), `SequenceNumber` (`long`), and `DepartmentNumber` (`int`) without assembly reflection.
2. **Zero-Reflection `StrongIdTypeHandler<TSelf, TValue>`**:
   - Demonstrates `SetValue(IDbDataParameter, TSelf)` and `Parse(object)` directly using `FakeDbParameter` (`0 B` reflection overhead).
3. **Assembly Scanning Overloads (Non-AOT, `RuntimeFeature.IsDynamicCodeSupported`)**:
   - Exercises `DapperStrongIdRegistry.RegisterFromAssembly(Assembly)` and `RegisterFromAssemblies(params Assembly[])` (explicitly marked `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`).
