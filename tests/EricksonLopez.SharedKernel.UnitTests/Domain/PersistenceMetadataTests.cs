// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.UnitTests.Domain;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

public sealed class PersistenceMetadataTests
{
    [Fact]
    public void TableAttribute_WhenConstructed_StoresNameAndSchema()
    {
        // Act
        var attr = new TableAttribute("orders")
        {
            Schema = "sales"
        };

        // Assert
        attr.Name.Should().Be("orders");
        attr.Schema.Should().Be("sales");
    }

    [Fact]
    public void ColumnAttribute_WhenConstructed_StoresColumnProperties()
    {
        // Act
        var attr = new ColumnAttribute("order_id")
        {
            IsPrimaryKey = true,
            IsDatabaseGenerated = true
        };

        // Assert
        attr.Name.Should().Be("order_id");
        attr.IsPrimaryKey.Should().BeTrue();
        attr.IsDatabaseGenerated.Should().BeTrue();
    }

    [Theory]
    [InlineData(AuditFieldType.CreatedAt)]
    [InlineData(AuditFieldType.CreatedBy)]
    [InlineData(AuditFieldType.UpdatedAt)]
    [InlineData(AuditFieldType.UpdatedBy)]
    public void AuditAttribute_WhenConstructed_StoresFieldType(AuditFieldType fieldType)
    {
        // Act
        var attr = new AuditAttribute(fieldType);

        // Assert
        attr.FieldType.Should().Be(fieldType);
    }

    [Fact]
    public void TenantScopedAttribute_WhenConstructed_Succeeds()
    {
        // Act
        var attr = new TenantScopedAttribute();

        // Assert
        attr.Should().NotBeNull();
    }

    [Fact]
    public void PropertyMetadata_WhenInvoked_DelegatesAccessors()
    {
        // Arrange
        var testObj = new TestEntity { Total = 100m };
        var prop = new PropertyMetadata(
            ClrName: nameof(TestEntity.Total),
            ClrType: typeof(decimal),
            ColumnName: "total",
            DatabaseType: "numeric(18,2)",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: obj => ((TestEntity)obj).Total,
            Setter: (obj, val) => ((TestEntity)obj).Total = (decimal)val!
        );

        // Act & Assert
        prop.Getter(testObj).Should().Be(100m);
        prop.Setter!(testObj, 250m);
        testObj.Total.Should().Be(250m);
        prop.ColumnName.Should().Be("total");
    }

    [Fact]
    public void PropertyMetadata_WithTypedAccessors_AvoidsBoxing()
    {
        // Arrange
        var testObj = new TestEntity { Id = Guid.NewGuid(), Total = 500m };
        Func<TestEntity, decimal> typedGetter = e => e.Total;
        Action<TestEntity, decimal> typedSetter = (e, v) => e.Total = v;

        var prop = new PropertyMetadata(
            ClrName: nameof(TestEntity.Total),
            ClrType: typeof(decimal),
            ColumnName: "total",
            DatabaseType: "numeric(18,2)",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: obj => ((TestEntity)obj).Total,
            Setter: (obj, val) => ((TestEntity)obj).Total = (decimal)val!)
        {
            StronglyTypedGetter = typedGetter,
            StronglyTypedSetter = typedSetter
        };

        // Act & Assert
        prop.GetValue<TestEntity, decimal>(testObj).Should().Be(500m);
        prop.SetValue(testObj, 750m);
        testObj.Total.Should().Be(750m);
        prop.GetValue<TestEntity, decimal>(testObj).Should().Be(750m);
    }

    [Fact]
    public void EntityMetadata_WithColumns_IndexesAndLooksUpColumns()
    {
        // Arrange
        var idProp = new PropertyMetadata(
            "Id", typeof(Guid), "id", "uuid", true, false, false, false, false, false,
            o => ((TestEntity)o).Id, (o, v) => ((TestEntity)o).Id = (Guid)v!);

        var totalProp = new PropertyMetadata(
            "Total", typeof(decimal), "total", "numeric", false, false, false, false, false, false,
            o => ((TestEntity)o).Total, (o, v) => ((TestEntity)o).Total = (decimal)v!);

        var metadata = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            TableName = "test_entities",
            Schema = "public",
            Columns = [idProp, totalProp],
            PrimaryKeys = [idProp]
        };

        // Act & Assert
        metadata.GetColumn("Id").Should().BeSameAs(idProp);
        metadata.TryGetColumn("Total", out var found).Should().BeTrue();
        found.Should().BeSameAs(totalProp);

        metadata.TryGetColumn("NonExistent", out var notFound).Should().BeFalse();
        notFound.Should().BeNull();

        Action act = () => metadata.GetColumn("NonExistent");
        act.Should().Throw<KeyNotFoundException>();
    }

    [Fact]
    public void EntityMetadata_WithSpecializedColumns_StoresAllMetadata()
    {
        var tenantProp = new PropertyMetadata(
            "TenantId", typeof(Guid), "tenant_id", "uuid", false, false, false, false, true, false,
            o => Guid.Empty, (o, v) => { });

        var softDeleteProp = new PropertyMetadata(
            "IsDeleted", typeof(bool), "is_deleted", "boolean", false, false, false, true, false, false,
            o => false, (o, v) => { });

        var concurrencyProp = new PropertyMetadata(
            "RowVersion", typeof(byte[]), "row_version", "bytea", false, false, false, false, false, true,
            o => Array.Empty<byte>(), (o, v) => { });

        var metadata = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            TableName = "test_entities",
            TenantColumn = tenantProp,
            SoftDeleteColumn = softDeleteProp,
            ConcurrencyToken = concurrencyProp
        };

        metadata.TenantColumn.Should().BeSameAs(tenantProp);
        metadata.SoftDeleteColumn.Should().BeSameAs(softDeleteProp);
        metadata.ConcurrencyToken.Should().BeSameAs(concurrencyProp);
    }

    [Fact]
    public void EntityMetadata_ColumnIndex_IsThreadSafeUnderConcurrency()
    {
        var idProp = new PropertyMetadata(
            "Id", typeof(Guid), "id", "uuid", true, false, false, false, false, false,
            o => ((TestEntity)o).Id, (o, v) => ((TestEntity)o).Id = (Guid)v!);

        var metadata = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            Columns = [idProp]
        };

        System.Threading.Tasks.Parallel.For(0, 50, _ =>
        {
            metadata.GetColumn("Id").Should().BeSameAs(idProp);
        });
    }

    [Fact]
    public void PropertyMetadata_FallbackAccessors_ShouldUseUntypedDelegates()
    {
        var testObj = new TestEntity { Id = Guid.NewGuid(), Total = 100m };
        var readOnlyProp = new PropertyMetadata(
            ClrName: nameof(TestEntity.Total),
            ClrType: typeof(decimal),
            ColumnName: "total",
            DatabaseType: "numeric(18,2)",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: o => ((TestEntity)o).Total,
            Setter: null);

        readOnlyProp.GetValue<TestEntity, decimal>(testObj).Should().Be(100m);
        // Setter is null, SetValue should be a safe no-op
        readOnlyProp.SetValue(testObj, 200m);
        testObj.Total.Should().Be(100m);

        var nullGetterProp = new PropertyMetadata(
            ClrName: "NullProp",
            ClrType: typeof(string),
            ColumnName: "null_prop",
            DatabaseType: "text",
            IsKey: false,
            IsNullable: true,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: _ => null,
            Setter: (o, v) => ((TestEntity)o).Total = 0m);

        nullGetterProp.GetValue<TestEntity, string>(testObj).Should().BeNull();
        nullGetterProp.SetValue(testObj, "new_val");
        testObj.Total.Should().Be(0m);

        var nullValueTypeProp = new PropertyMetadata(
            ClrName: "NullInt",
            ClrType: typeof(int),
            ColumnName: "null_int",
            DatabaseType: "integer",
            IsKey: false,
            IsNullable: true,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: _ => null,
            Setter: null);

        // When val is null, it must return default(int) without throwing cast exception
        nullValueTypeProp.GetValue<TestEntity, int>(testObj).Should().Be(0);
        nullValueTypeProp.GetValue<TestEntity, Guid>(testObj).Should().Be(Guid.Empty);
    }

    [Fact]
    public void EntityMetadata_DefaultsAndExceptionMessage_ShouldBeVerified()
    {
        var meta = new EntityMetadata
        {
            ClrType = typeof(TestEntity)
        };

        meta.TableName.Should().Be(string.Empty);
        meta.Schema.Should().Be("public");

        var act = () => meta.GetColumn("MissingProp");
        act.Should().Throw<KeyNotFoundException>()
            .WithMessage("Column 'MissingProp' not found on entity 'TestEntity'.");
    }

    [Fact]
    public void PropertyMetadata_AllPropertiesAndWithMutation_ExposeExactValues()
    {
        Func<object, object?> getter = o => ((TestEntity)o).Total;
        Action<object, object?> setter = (o, v) => ((TestEntity)o).Total = (decimal)v!;
        Func<TestEntity, decimal> typedGetter = e => e.Total;
        Action<TestEntity, decimal> typedSetter = (e, v) => e.Total = v;

        var prop = new PropertyMetadata(
            ClrName: nameof(TestEntity.Total),
            ClrType: typeof(decimal),
            ColumnName: "total_amount",
            DatabaseType: "numeric(18,2)",
            IsKey: true,
            IsNullable: true,
            IsAuditColumn: true,
            IsSoftDeleteColumn: true,
            IsTenantColumn: true,
            IsConcurrencyToken: true,
            Getter: getter,
            Setter: setter)
        {
            StronglyTypedGetter = typedGetter,
            StronglyTypedSetter = typedSetter
        };

        prop.ClrName.Should().Be(nameof(TestEntity.Total));
        prop.ClrType.Should().Be<decimal>();
        prop.ColumnName.Should().Be("total_amount");
        prop.DatabaseType.Should().Be("numeric(18,2)");
        prop.IsKey.Should().BeTrue();
        prop.IsNullable.Should().BeTrue();
        prop.IsAuditColumn.Should().BeTrue();
        prop.IsSoftDeleteColumn.Should().BeTrue();
        prop.IsTenantColumn.Should().BeTrue();
        prop.IsConcurrencyToken.Should().BeTrue();
        prop.Getter.Should().BeSameAs(getter);
        prop.Setter.Should().BeSameAs(setter);
        prop.StronglyTypedGetter.Should().BeSameAs(typedGetter);
        prop.StronglyTypedSetter.Should().BeSameAs(typedSetter);

        var cloned = prop with { ColumnName = "total_v2", IsKey = false };
        cloned.ColumnName.Should().Be("total_v2");
        cloned.IsKey.Should().BeFalse();
        cloned.DatabaseType.Should().Be("numeric(18,2)");
        prop.IsKey.Should().BeTrue();
    }

    [Fact]
    public void EntityMetadata_MutatingCallerListsAfterConstruction_DoesNotMutateColumnsOrDesyncIndex()
    {
        var idProp = new PropertyMetadata(
            "Id", typeof(Guid), "id", "uuid", true, false, false, false, false, false,
            o => ((TestEntity)o).Id, (o, v) => ((TestEntity)o).Id = (Guid)v!);

        var totalProp = new PropertyMetadata(
            "Total", typeof(decimal), "total", "numeric", false, false, false, false, false, false,
            o => ((TestEntity)o).Total, (o, v) => ((TestEntity)o).Total = (decimal)v!);

        var extraProp = new PropertyMetadata(
            "Extra", typeof(string), "extra", "text", false, true, false, false, false, false,
            _ => null, null);

        var callerColumns = new List<PropertyMetadata> { idProp, totalProp };
        var callerPks = new List<PropertyMetadata> { idProp };

        var metadata = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            TableName = "orders",
            Columns = callerColumns,
            PrimaryKeys = callerPks
        };

        // Mutate caller lists aggressively after EntityMetadata creation
        callerColumns.Add(extraProp);
        callerColumns[0] = extraProp;
        callerPks.Clear();

        metadata.Columns.Should().HaveCount(2);
        metadata.Columns[0].Should().BeSameAs(idProp);
        metadata.Columns[1].Should().BeSameAs(totalProp);
        metadata.PrimaryKeys.Should().ContainSingle().Which.Should().BeSameAs(idProp);

        metadata.TryGetColumn("Extra", out var missing).Should().BeFalse();
        missing.Should().BeNull();
        metadata.GetColumn("Id").Should().BeSameAs(idProp);
        metadata.GetColumn("Total").Should().BeSameAs(totalProp);

        // Exercise non-generic IEnumerable and with-clone SnapshotReadOnlyList fast-path
        IEnumerable nonGeneric = metadata.Columns;
        var enumerator = nonGeneric.GetEnumerator();
        enumerator.MoveNext().Should().BeTrue();
        enumerator.Current.Should().BeSameAs(idProp);

        var cloned = metadata with { TableName = "orders_v2" };
        cloned.Columns.Should().BeSameAs(metadata.Columns);
        cloned.GetColumn("Total").Should().BeSameAs(totalProp);

        // Passing an existing SnapshotReadOnlyList into init property reuses the immutable snapshot instance
        var rebuiltFromSnapshot = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            TableName = "orders_v3",
            Columns = metadata.Columns,
            PrimaryKeys = metadata.PrimaryKeys
        };
        rebuiltFromSnapshot.Columns.Should().BeSameAs(metadata.Columns);
        rebuiltFromSnapshot.PrimaryKeys.Should().BeSameAs(metadata.PrimaryKeys);

        // Null / empty source snapshots
        var emptyMeta = new EntityMetadata { ClrType = typeof(TestEntity), Columns = null!, PrimaryKeys = Array.Empty<PropertyMetadata>() };
        emptyMeta.Columns.Should().BeEmpty();
        emptyMeta.PrimaryKeys.Should().BeEmpty();
    }

    [Fact]
    public async Task EntityMetadata_WithConcurrentBarrierInitialization_InitializesIndexThreadSafely()
    {
        var idProp = new PropertyMetadata(
            "Id", typeof(Guid), "id", "uuid", true, false, false, false, false, false,
            o => ((TestEntity)o).Id, (o, v) => ((TestEntity)o).Id = (Guid)v!);
        var totalProp = new PropertyMetadata(
            "Total", typeof(decimal), "total", "numeric", false, false, false, false, false, false,
            o => ((TestEntity)o).Total, (o, v) => ((TestEntity)o).Total = (decimal)v!);

        var metadata = new EntityMetadata
        {
            ClrType = typeof(TestEntity),
            Columns = [idProp, totalProp],
            PrimaryKeys = [idProp]
        };

        const int workerCount = 16;
        using var ready = new CountdownEvent(workerCount);
        using var go = new ManualResetEventSlim(false);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var tasks = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, workerCount), _ => Task.Factory.StartNew(async () =>
        {
            ready.Signal();
            go.Wait(cts.Token);
            await Task.Yield();
            metadata.GetColumn("Id").Should().BeSameAs(idProp);
            metadata.TryGetColumn("Total", out var col).Should().BeTrue();
            col.Should().BeSameAs(totalProp);
            metadata.TryGetColumn("Unknown", out var none).Should().BeFalse();
            none.Should().BeNull();
        }, cts.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()));

        ready.Wait(cts.Token);
        go.Set();
        await Task.WhenAll(tasks);
    }

    [Fact]
    public void GetColumn_WhenClrNameIsNull_ThrowsArgumentNullException()
    {
        var metadata = new EntityMetadata { ClrType = typeof(TestEntity) };

        Action act = () => metadata.GetColumn(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("clrName");
    }

    [Fact]
    public void TryGetColumn_WhenClrNameIsNull_ThrowsArgumentNullException()
    {
        var metadata = new EntityMetadata { ClrType = typeof(TestEntity) };

        Action act = () => metadata.TryGetColumn(null!, out _);

        act.Should().Throw<ArgumentNullException>().WithParameterName("clrName");
    }

    private sealed class TestEntity
    {
        public Guid Id { get; set; }
        public decimal Total { get; set; }
    }
}
