# Internationalization & Culture Invariance (i18n)

---

## 1. Domain Primitive Invariance

Dapper BCL type handlers (`DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, `TimeOnlyTypeHandler`) and persistence metadata lookups (`EntityMetadata` using `StringComparer.Ordinal`) enforce `CultureInfo.InvariantCulture` and ordinal semantics to prevent locale-dependent parsing and lookup bugs across platforms.
