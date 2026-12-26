# Serialization & NativeAOT Specifications (`v5.0.0`)

---

## 1. `System.Text.Json` Integration (`EricksonLopez.SharedKernel.Json`)

- **AOT-Safe Contract Modifier**: `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases(JsonTypeInfo)` strips legacy `EventId` and `OccurredOn` alias properties from `DomainEvent` JSON payloads and is compatible with `System.Text.Json` source generation (`JsonSerializerContext`).
- **Dynamic StrongId Converters (Non-AOT)**: `StrongIdJsonConverter<TSelf, TValue>` (including `ReadAsPropertyName`/`WriteAsPropertyName` dictionary key support) and `StrongIdJsonConverterFactory` target `IStrongId<TSelf, TValue>` and carry `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`.
