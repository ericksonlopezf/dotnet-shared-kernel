// Copyright © Erickson Lopez. MIT License.

using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Sample.Data;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

// ── Assembly attribute: documents intent to use compile-time DapperRegistrationGenerator.
// The generator emits GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds()
// for every IStrongId type discovered at compile time — zero reflection, 100% AOT-safe.
[assembly: EricksonLopez.SharedKernel.Dapper.GenerateDapperStrongIdRegistrations]

namespace EricksonLopez.SharedKernel.Showcase.Support
{
    public static class Showcase
    {
        public static void PrintHeader(string title)
        {
            Console.WriteLine($"┌─ {title} {new string('─', Math.Max(0, 68 - title.Length))}");
            Console.WriteLine();
        }
    }
}

namespace EricksonLopez.SharedKernel.Sample.Types
{
    /// <summary>Guid-backed strongly-typed Order identifier.</summary>
    public readonly record struct OrderId(Guid Value) : IStrongId<OrderId, Guid>
    {
        public static string PrimitiveName => nameof(OrderId);
        public bool IsDefault => Value == Guid.Empty;
        public static OrderId Empty => new(Guid.Empty);
        public static OrderId Create() => new(Guid.CreateVersion7());
        public static OrderId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out OrderId result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>Guid-backed strongly-typed Customer identifier.</summary>
    public readonly record struct CustomerId(Guid Value) : IStrongId<CustomerId, Guid>
    {
        public static string PrimitiveName => nameof(CustomerId);
        public bool IsDefault => Value == Guid.Empty;
        public static CustomerId Empty => new(Guid.Empty);
        public static CustomerId Create() => new(Guid.CreateVersion7());
        public static CustomerId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out CustomerId result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>String-backed strongly-typed identifier.</summary>
    public readonly record struct CustomerReferenceCode(string Value) : IStrongId<CustomerReferenceCode, string>
    {
        public static string PrimitiveName => nameof(CustomerReferenceCode);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static CustomerReferenceCode Empty => new(string.Empty);
        public static CustomerReferenceCode Create() => throw new NotSupportedException();
        public static CustomerReferenceCode Create(string value) => new(value);
        public static bool TryCreate(string value, out CustomerReferenceCode result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>Long-backed strongly-typed identifier.</summary>
    public readonly record struct SequenceNumber(long Value) : IStrongId<SequenceNumber, long>
    {
        public static string PrimitiveName => nameof(SequenceNumber);
        public bool IsDefault => Value == 0;
        public static SequenceNumber Empty => new(0);
        public static SequenceNumber Create() => throw new NotSupportedException();
        public static SequenceNumber Create(long value) => new(value);
        public static bool TryCreate(long value, out SequenceNumber result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>Int-backed strongly-typed identifier.</summary>
    public readonly record struct DepartmentNumber(int Value) : IStrongId<DepartmentNumber, int>
    {
        public static string PrimitiveName => nameof(DepartmentNumber);
        public bool IsDefault => Value == 0;
        public static DepartmentNumber Empty => new(0);
        public static DepartmentNumber Create() => throw new NotSupportedException();
        public static DepartmentNumber Create(int value) => new(value);
        public static bool TryCreate(int value, out DepartmentNumber result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>Article SKU strongly-typed identifier generated or defined.</summary>
    public readonly record struct GeneratedArticleSku(string Value) : IStrongId<GeneratedArticleSku, string>
    {
        public static string PrimitiveName => nameof(GeneratedArticleSku);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static GeneratedArticleSku Empty => new(string.Empty);
        public static GeneratedArticleSku Create() => throw new NotSupportedException();
        public static GeneratedArticleSku Create(string value) => new(value);
        public static bool TryCreate(string value, out GeneratedArticleSku result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    /// <summary>
    /// Demonstrates a <c>readonly record struct</c> strongly-typed identifier implementing <see cref="IStrongId{TSelf, TValue}"/>
    /// discovered at compile time by <c>DapperRegistrationGenerator</c>.
    /// </summary>
    public readonly record struct ShowcaseGeneratedOrderId(Guid Value)
        : IStrongId<ShowcaseGeneratedOrderId, Guid>
    {
        public static string PrimitiveName => nameof(ShowcaseGeneratedOrderId);
        public bool IsDefault => EqualityComparer<Guid>.Default.Equals(Value, default!);
        public static ShowcaseGeneratedOrderId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out ShowcaseGeneratedOrderId result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
        public static ShowcaseGeneratedOrderId New() => new(Guid.NewGuid());
        public static ShowcaseGeneratedOrderId Create() => new(Guid.NewGuid());
        public static ShowcaseGeneratedOrderId Empty => new(Guid.Empty);
        public bool IsEmpty => Value == Guid.Empty;
        public override string ToString() => Value.ToString();
        public static implicit operator Guid(ShowcaseGeneratedOrderId id) => id.Value;
        public static explicit operator ShowcaseGeneratedOrderId(Guid value) => new(value);
    }

    /// <summary>Guid-backed strongly-typed identifier implementing <see cref="IEntityId{TSelf}"/> from core SharedKernel.</summary>
    public readonly record struct InvoiceId(Guid Value) : IEntityId<InvoiceId>
    {
        public static InvoiceId Create(Guid value) => new(value);
        public static InvoiceId Create() => new(Guid.CreateVersion7());

        public static InvoiceId Parse(string s, IFormatProvider? provider)
            => new(Guid.Parse(s, provider));

        public static bool TryParse([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, IFormatProvider? provider, out InvoiceId result)
        {
            if (Guid.TryParse(s, provider, out var guid))
            {
                result = new(guid);
                return true;
            }

            result = default;
            return false;
        }
    }

    /// <summary>Sample DTO demonstrating JSON serialization of multiple strongly typed IDs.</summary>
    public sealed record OrderSummaryDto(
        OrderId OrderId,
        CustomerId CustomerId,
        CustomerReferenceCode CustomerRef,
        SequenceNumber Sequence,
        DepartmentNumber Department,
        decimal Total);
}

namespace EricksonLopez.SharedKernel.Sample.Domain
{
    /// <summary>Domain event raised when a customer is registered.</summary>
    public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Name, string Email) : DomainEvent;

    /// <summary>Domain event raised when an order is created.</summary>
    public sealed record OrderCreatedEvent(OrderId OrderId, CustomerId CustomerId) : DomainEvent;

    /// <summary>Domain event raised when a line item is added to an order.</summary>
    public sealed record OrderLineAddedEvent(OrderId OrderId, string ProductName, decimal Price, int Quantity) : DomainEvent;

    /// <summary>OrderLine entity inside the Order aggregate boundary.</summary>
    public sealed class OrderLine : Entity<Guid>
    {
        public string ProductName { get; }
        public decimal UnitPrice { get; }
        public int Quantity { get; }

        public OrderLine(Guid id, string productName, decimal unitPrice, int quantity) : base(id)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(productName);
            if (unitPrice < 0)
                throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

            ProductName = productName;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }

        public decimal CalculateLineTotal() => UnitPrice * Quantity;
    }

    /// <summary>Order Aggregate Root.</summary>
    public sealed class Order : AggregateRoot<OrderId>
    {
        private readonly List<OrderLine> _lines = [];

        public CustomerId CustomerId { get; }
        public IReadOnlyList<OrderLine> Lines => _lines;

        private Order(OrderId id, CustomerId customerId) : base(id)
        {
            CustomerId = customerId;
        }

        public static Order Create(OrderId id, CustomerId customerId)
        {
            var order = new Order(id, customerId);
            order.RaiseDomainEvent(new OrderCreatedEvent(id, customerId));
            return order;
        }

        public static Order Hydrate(OrderId id, CustomerId customerId, IEnumerable<OrderLine>? lines = null)
        {
            var order = new Order(id, customerId);
            if (lines != null)
            {
                order._lines.AddRange(lines);
            }
            return order;
        }

        public void AddItem(string productName, decimal unitPrice, int quantity)
        {
            var line = new OrderLine(Guid.CreateVersion7(), productName, unitPrice, quantity);
            _lines.Add(line);
            RaiseDomainEvent(new OrderLineAddedEvent(Id, productName, unitPrice, quantity));
        }

        public decimal CalculateTotal()
        {
            decimal total = 0m;
            for (int i = 0; i < _lines.Count; i++)
            {
                total += _lines[i].CalculateLineTotal();
            }
            return total;
        }
    }

    /// <summary>Customer Aggregate Root.</summary>
    public sealed class Customer : AggregateRoot<CustomerId>
    {
        public string Name { get; private set; }
        public string Email { get; private set; }

        private Customer(CustomerId id, string name, string email) : base(id)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(email);

            Name = name;
            Email = email;
        }

        public static Customer Register(CustomerId id, string name, string email)
        {
            var customer = new Customer(id, name, email);
            customer.RaiseDomainEvent(new CustomerRegisteredEvent(id, name, email));
            return customer;
        }

        public static Customer Hydrate(CustomerId id, string name, string email)
        {
            return new Customer(id, name, email);
        }
    }

    /// <summary>Product entity for cross-type comparison.</summary>
    public sealed class SimpleProduct : Entity<Guid>
    {
        public string Title { get; }

        public SimpleProduct(Guid id, string title) : base(id)
        {
            Title = title;
        }
    }

    /// <summary>
    /// Represents a vendor entity evaluated in cross-type comparison scenarios.
    /// </summary>
    public sealed class SimpleVendor : Entity<Guid>
    {
        public string CompanyName { get; }

        public SimpleVendor(Guid id, string companyName) : base(id)
        {
            CompanyName = companyName;
        }
    }

    /// <summary>
    /// Demonstrates <see cref="DomainEvent(EventId, DateTimeOffset)"/> with an explicit constructor.
    /// </summary>
    public sealed record ExplicitIdTestEvent : DomainEvent
    {
        public string Payload { get; }

        public ExplicitIdTestEvent(EventId id, DateTimeOffset occurredAt, string payload)
            : base(id, occurredAt)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(payload);
            Payload = payload;
        }
    }

    /// <summary>
    /// Demonstrates <see cref="DomainEvent(Guid, DateTimeOffset)"/> with a rehydration constructor.
    /// </summary>
    public sealed record RehydratedTestEvent : DomainEvent
    {
        public string Source { get; }

        public RehydratedTestEvent(Guid eventId, DateTimeOffset occurredOn, string source)
            : base(new EventId(eventId), occurredOn)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(source);
            Source = source;
        }
    }

    /// <summary>
    /// Represents a cross-bounded context aggregate referencing a foreign aggregate by strongly-typed identifier.
    /// </summary>
    public sealed class SalesOrderBoundedContextAggregate : AggregateRoot<OrderId>
    {
        public CustomerReferenceCode ItemSku { get; }

        public SalesOrderBoundedContextAggregate(OrderId id, CustomerReferenceCode itemSku) : base(id)
        {
            ItemSku = itemSku;
        }
    }

    /// <summary>
    /// Demonstrates <see cref="AuditableAggregateRoot{TId}"/> audit lifecycle methods and constructor overloads.
    /// </summary>
    public sealed class AuditableOrderAggregate : AuditableAggregateRoot<OrderId>
    {
        public AuditableOrderAggregate()
        {
        }

        public AuditableOrderAggregate(OrderId id) : base(id)
        {
        }

        public AuditableOrderAggregate(OrderId id, Guid createdBy, DateTimeOffset createdAt)
            : base(id, createdBy, createdAt)
        {
        }

        public AuditableOrderAggregate(
            OrderId id,
            DateTimeOffset createdAt,
            string? createdBy,
            DateTimeOffset? lastModifiedAt,
            string? lastModifiedBy)
            : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy)
        {
        }

        public void RecordCreation(Guid actorId, DateTimeOffset timestamp) => MarkCreated(actorId, timestamp);
        public void RecordCreation(string? actor, DateTimeOffset timestamp) => MarkCreated(actor, timestamp);
        public void RecordUpdate(Guid actorId, DateTimeOffset timestamp) => MarkUpdated(actorId, timestamp);
        public void RecordUpdate(string? actor, DateTimeOffset timestamp) => MarkUpdated(actor, timestamp);
        public void RecordDeletion(Guid actorId, DateTimeOffset timestamp) => MarkDeleted(actorId, timestamp);
        public void RecordDeletion(string? actor, DateTimeOffset timestamp) => MarkDeleted(actor, timestamp);
        public void EmitAuditTouchEvent(OrderId orderId, CustomerId customerId) => RaiseDomainEvent(new OrderCreatedEvent(orderId, customerId));
    }

    /// <summary>
    /// Demonstrates <see cref="AuditableEntity{TId}"/> audit lifecycle methods and constructor overloads.
    /// </summary>
    public sealed class AuditableOrderItemEntity : AuditableEntity<Guid>
    {
        public AuditableOrderItemEntity()
        {
        }

        public AuditableOrderItemEntity(Guid id) : base(id)
        {
        }

        public AuditableOrderItemEntity(Guid id, Guid createdBy, DateTimeOffset createdAt)
            : base(id, createdBy, createdAt)
        {
        }

        public AuditableOrderItemEntity(
            Guid id,
            DateTimeOffset createdAt,
            string? createdBy,
            DateTimeOffset? lastModifiedAt,
            string? lastModifiedBy)
            : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy)
        {
        }

        public void RecordCreation(Guid actorId, DateTimeOffset timestamp) => MarkCreated(actorId, timestamp);
        public void RecordCreation(string? actor, DateTimeOffset timestamp) => MarkCreated(actor, timestamp);
        public void RecordUpdate(Guid actorId, DateTimeOffset timestamp) => MarkUpdated(actorId, timestamp);
        public void RecordUpdate(string? actor, DateTimeOffset timestamp) => MarkUpdated(actor, timestamp);
        public void RecordDeletion(Guid actorId, DateTimeOffset timestamp) => MarkDeleted(actorId, timestamp);
        public void RecordDeletion(string? actor, DateTimeOffset timestamp) => MarkDeleted(actor, timestamp);
    }

    /// <summary>
    /// Demonstrates ORM materialization using the protected parameterless constructor and <see langword="protected init"/> Id.
    /// </summary>
    public sealed class HydratedLegacyOrder : AggregateRoot<OrderId>
    {
        private HydratedLegacyOrder()
        {
        }

        public static HydratedLegacyOrder Materialize(OrderId id) => new() { Id = id };
    }

    /// <summary>
    /// Persistence-annotated entity discovered at compile time by <c>MetadataSourceGenerator</c>.
    /// </summary>
    [Table("invoices", Schema = "billing")]
    [TenantScoped]
    public sealed class TrackedInvoiceEntity : AggregateRoot<InvoiceId>
    {
        [Column("invoice_id", IsPrimaryKey = true, IsDatabaseGenerated = false)]
        public new InvoiceId Id => base.Id;

        [Column("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [Column("amount")]
        public decimal Amount { get; set; }

        [Audit(AuditFieldType.CreatedAt)]
        [Column("created_at")]
        public DateTimeOffset CreatedAt { get; set; }

        [Audit(AuditFieldType.CreatedBy)]
        [Column("created_by")]
        public string CreatedBy { get; set; } = string.Empty;

        [Audit(AuditFieldType.UpdatedAt)]
        [Column("updated_at")]
        public DateTimeOffset? UpdatedAt { get; set; }

        [Audit(AuditFieldType.UpdatedBy)]
        [Column("updated_by")]
        public string? UpdatedBy { get; set; }

        [Audit(AuditFieldType.Version)]
        [Column("row_version")]
        public int Version { get; set; }

        [Column("is_deleted")]
        public bool IsDeleted { get; set; }

        public TrackedInvoiceEntity(InvoiceId id) : base(id)
        {
        }
    }
}

namespace EricksonLopez.SharedKernel.Sample.Data
{
    /// <summary>Showcase EF Core DbContext demonstrating model configuration and StrongIdValueConverters.</summary>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "EF Core in-memory model configuration")]
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "EF Core in-memory model configuration")]
    public sealed class ShowcaseDbContext : DbContext
    {
        public DbSet<Customer> Customers => Set<Customer>();

        public ShowcaseDbContext(DbContextOptions<ShowcaseDbContext> options) : base(options)
        {
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureStrongId<CustomerId, Guid>();
            configurationBuilder.ConfigureStrongId<OrderId, Guid>();
            base.ConfigureConventions(configurationBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(builder =>
            {
                builder.HasKey(c => c.Id);
                builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
                builder.Property(c => c.Email).IsRequired().HasMaxLength(200);
            });

            modelBuilder.IgnoreDomainEvents();

            base.OnModelCreating(modelBuilder);
        }
    }

    /// <summary>
    /// Advanced DbContext demonstrating <see cref="SharedKernelModelConfigurationExtensions.ConfigureStrongIdsFromAssembly"/>.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "EF Core in-memory model configuration")]
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "EF Core in-memory model configuration")]
    public sealed class AdvancedShowcaseDbContext : DbContext
    {
        public DbSet<Customer> Customers => Set<Customer>();

        public AdvancedShowcaseDbContext(DbContextOptions<AdvancedShowcaseDbContext> options) : base(options)
        {
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureStrongIdsFromAssembly(typeof(AdvancedShowcaseDbContext).Assembly);
            configurationBuilder.ConfigureStrongIdsFromAssemblies(typeof(AdvancedShowcaseDbContext).Assembly);
            base.ConfigureConventions(configurationBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(builder =>
            {
                builder.HasKey(c => c.Id);
                builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
                builder.Property(c => c.Email).IsRequired().HasMaxLength(200);
            });
            modelBuilder.IgnoreDomainEvents();
            base.OnModelCreating(modelBuilder);
        }
    }

    /// <summary>Delegate domain event dispatcher implementation for testing &amp; demonstrations.</summary>
    public sealed class DelegateDomainEventDispatcher : IDomainEventDispatcher
    {
        private readonly Func<IReadOnlyList<IDomainEvent>, ValueTask> _handler;

        public DelegateDomainEventDispatcher(Func<IReadOnlyList<IDomainEvent>, ValueTask> handler)
        {
            _handler = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        {
            return _handler(domainEvents);
        }

        public void Dispatch(IReadOnlyList<IDomainEvent> domainEvents)
        {
            _handler(domainEvents).AsTask().GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// No-op <see cref="IDomainEventDispatcher"/> with a public parameterless constructor.
    /// </summary>
    public sealed class NullDomainEventDispatcher : IDomainEventDispatcher
    {
        public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;

        public void Dispatch(IReadOnlyList<IDomainEvent> domainEvents)
        {
        }
    }

    /// <summary>Fake IDbDataParameter for verifying Dapper TypeHandlers without a live database.</summary>
#pragma warning disable CS8766, CS8767
    public sealed class FakeDbParameter : IDbDataParameter
    {
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable => true;
        public string? ParameterName { get; set; } = string.Empty;
        public string? SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
    }
#pragma warning restore CS8766, CS8767
}
