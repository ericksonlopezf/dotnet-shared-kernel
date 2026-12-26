// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using Dapper;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.Dapper.Tests.Fakes;
using Xunit;

namespace EricksonLopez.SharedKernel.Dapper.Tests;

/// <summary>
/// Verifies convention-based Dapper type handler registration for strongly-typed domain identifiers.
/// </summary>
[Collection("DapperRegistryTests")]
public class ConventionStrongIdDapperTests
{
    [Fact]
    public void RegisterByConvention_WithNullAssembly_ThrowsArgumentNullException()
    {
        var act = () => DapperStrongIdRegistry.RegisterByConvention(null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("assembly");
    }

    [Fact]
    public void RegisterByConvention_WithCustomFilter_RegistersMatchingTypes()
    {
        var assembly = typeof(FakeConventionUserId).Assembly;

        // Register with filter selecting FakeConventionUserId
        DapperStrongIdRegistry.RegisterByConvention(assembly, type => type == typeof(FakeConventionUserId));

        var expectedGuid = Guid.NewGuid();
        var handler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(FakeConventionUserId));

        handler.Should().NotBeNull();
        handler.Should().BeOfType<ConventionStrongIdTypeHandler<FakeConventionUserId>>();

        var param = new FakeDbDataParameter();
        handler!.SetValue(param, new FakeConventionUserId(expectedGuid));
        param.Value.Should().Be(expectedGuid);

        var parsed = handler.Parse(typeof(FakeConventionUserId), expectedGuid);
        parsed.Should().BeOfType<FakeConventionUserId>();
        ((FakeConventionUserId)parsed).Value.Should().Be(expectedGuid);
    }

    [Fact]
    public void RegisterByConvention_WithoutFilter_AppliesDefaultNamingConvention()
    {
        var assembly = typeof(FakeConventionUserId).Assembly;

        // Register with default naming convention (*Id struct with Value property)
        DapperStrongIdRegistry.RegisterByConvention(assembly);

        var handler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(FakeConventionUserId));
        handler.Should().NotBeNull();
    }

    public readonly record struct TestGuidId(Guid Value);
    public readonly record struct TestStringId(string Value);
    public readonly record struct TestIntId(int Value);
    public readonly record struct TestLongId(long Value);
    public readonly record struct TestShortId(short Value);
    public readonly record struct TestByteId(byte Value);
    public readonly record struct TestBoolId(bool Value);
    public readonly record struct TestDateTimeId(DateTime Value);
    public readonly record struct TestDateTimeOffsetId(DateTimeOffset Value);
    public readonly record struct TestDateOnlyId(DateOnly Value);
    public readonly record struct TestTimeOnlyId(TimeOnly Value);
    public readonly record struct TestDecimalId(decimal Value);
    public readonly record struct TestDoubleId(double Value);
    public readonly record struct TestFloatId(float Value);
    public readonly record struct TestCustomObjId(object Value);
    public class TestClassStringId { public string? Value { get; set; } public TestClassStringId(string? value) { Value = value; } }

    private static ConventionStrongIdTypeHandler<T> CreateHandler<T>()
    {
        var prop = typeof(T).GetProperty("Value")!;
        var ctor = typeof(T).GetConstructor([prop.PropertyType])!;
        return new ConventionStrongIdTypeHandler<T>(prop, ctor);
    }

    [Fact]
    public void Constructor_WithNullPropertyOrConstructor_ThrowsArgumentNullException()
    {
        var prop = typeof(TestGuidId).GetProperty("Value")!;
        var ctor = typeof(TestGuidId).GetConstructor([typeof(Guid)])!;

        var act1 = () => new ConventionStrongIdTypeHandler<TestGuidId>(null!, ctor);
        act1.Should().Throw<ArgumentNullException>().WithParameterName("valueProp");

        var act2 = () => new ConventionStrongIdTypeHandler<TestGuidId>(prop, null!);
        act2.Should().Throw<ArgumentNullException>().WithParameterName("constructor");
    }

    [Fact]
    public void SetValue_WithNullParameter_ThrowsArgumentNullException()
    {
        var handler = CreateHandler<TestGuidId>();
        var act = () => handler.SetValue(null!, new TestGuidId(Guid.NewGuid()));
        act.Should().Throw<ArgumentNullException>().WithParameterName("parameter");
    }

    [Fact]
    public void SetValue_WithNullInstanceOrNullInner_SetsDBNull()
    {
        var handler = CreateHandler<TestClassStringId>();
        var param = new FakeDbDataParameter();

        handler.SetValue(param, null);
        param.Value.Should().Be(DBNull.Value);

        handler.SetValue(param, new TestClassStringId(null));
        param.Value.Should().Be(DBNull.Value);
    }

    [Fact]
    public void SetValue_ForSupportedPrimitives_InfersCorrectDbTypes()
    {
        void VerifyDbType<T>(T instance, System.Data.DbType? expectedDbType)
        {
            var handler = CreateHandler<T>();
            var param = new FakeDbDataParameter();
            handler.SetValue(param, instance);
            if (expectedDbType.HasValue)
            {
                param.DbType.Should().Be(expectedDbType.Value);
            }
        }

        VerifyDbType(new TestGuidId(Guid.NewGuid()), System.Data.DbType.Guid);
        VerifyDbType(new TestStringId("test"), System.Data.DbType.String);
        VerifyDbType(new TestIntId(42), System.Data.DbType.Int32);
        VerifyDbType(new TestLongId(42L), System.Data.DbType.Int64);
        VerifyDbType(new TestShortId((short)42), System.Data.DbType.Int16);
        VerifyDbType(new TestByteId((byte)42), System.Data.DbType.Byte);
        VerifyDbType(new TestBoolId(true), System.Data.DbType.Boolean);
        VerifyDbType(new TestDateTimeId(DateTime.UtcNow), System.Data.DbType.DateTime2);
        VerifyDbType(new TestDateTimeOffsetId(DateTimeOffset.UtcNow), System.Data.DbType.DateTimeOffset);
        VerifyDbType(new TestDateOnlyId(new DateOnly(2026, 9, 20)), System.Data.DbType.Date);
        VerifyDbType(new TestTimeOnlyId(new TimeOnly(12, 0)), System.Data.DbType.Time);
        VerifyDbType(new TestDecimalId(10.5m), System.Data.DbType.Decimal);
        VerifyDbType(new TestDoubleId(10.5), System.Data.DbType.Double);
        VerifyDbType(new TestFloatId(10.5f), System.Data.DbType.Single);
        VerifyDbType(new TestCustomObjId(new object()), null);
    }

    [Fact]
    public void Parse_WithNullOrDBNull_ThrowsDataException()
    {
        var handler = CreateHandler<TestGuidId>();
        var act1 = () => handler.Parse(null!);
        act1.Should().Throw<System.Data.DataException>()
            .WithMessage($"Cannot map null database value to strong identifier '{typeof(TestGuidId).FullName}'.");

        var act2 = () => handler.Parse(DBNull.Value);
        act2.Should().Throw<System.Data.DataException>()
            .WithMessage($"Cannot map null database value to strong identifier '{typeof(TestGuidId).FullName}'.");
    }

    [Fact]
    public void Parse_WithGuidAndString_HandlesBoth()
    {
        var handler = CreateHandler<TestGuidId>();
        var guid = Guid.NewGuid();

        handler.Parse(guid).Value.Should().Be(guid);
        handler.Parse(guid.ToString()).Value.Should().Be(guid);

        var act = () => handler.Parse("not-a-valid-guid");
        act.Should().Throw<System.Data.DataException>()
            .WithMessage($"Cannot convert value 'not-a-valid-guid' of type '{typeof(string).FullName}' to '{typeof(TestGuidId).FullName}'.");
    }

    [Fact]
    public void Parse_WithConvertibleAndIncompatibleTypes_HandlesOrThrowsDataException()
    {
        var handler = CreateHandler<TestIntId>();

        handler.Parse(42).Value.Should().Be(42);
        handler.Parse("42").Value.Should().Be(42);
        handler.Parse(42L).Value.Should().Be(42);

        var act = () => handler.Parse("not-a-number");
        act.Should().Throw<System.Data.DataException>()
            .WithMessage($"Cannot convert value 'not-a-number' of type '{typeof(string).FullName}' to '{typeof(TestIntId).FullName}'.");
    }

    [Fact]
    public void Parse_WithNonConvertibleValueMatchingTarget_BypassesConvertChangeType()
    {
        // DateOnly does not implement IConvertible; Convert.ChangeType throws InvalidCastException.
        // The value.GetType() == _valueProp.PropertyType branch directly returns _factory(value).
        var handler = CreateHandler<TestDateOnlyId>();
        var expected = new DateOnly(2026, 9, 21);

        var result = handler.Parse(expected);
        result.Value.Should().Be(expected);
    }

    [Fact]
    public void Parse_WithClassBasedStrongId_InstantiatesReferenceTypeCorrectly()
    {
        var handler = CreateHandler<TestClassStringId>();
        var result = handler.Parse("class-strong-id-test");
        result.Should().NotBeNull();
        result.Value.Should().Be("class-strong-id-test");
    }

    public readonly record struct LocalConventionId(Guid Value) : IStrongId<LocalConventionId, Guid>
    {
        public static string PrimitiveName => nameof(LocalConventionId);
        public bool IsDefault => Value == Guid.Empty;
        public static LocalConventionId Empty => new(Guid.Empty);
        public static LocalConventionId Create() => new(Guid.NewGuid());
        public static LocalConventionId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out LocalConventionId result, out PrimitiveError validationError) { result = new(value); validationError = default; return true; }
    }

    public abstract class AbstractConventionId
    {
        public Guid Value => Guid.Empty;
    }

    public interface IInterfaceConventionId : IStrongId<LocalConventionId, Guid> { }

    public readonly record struct ConventionTestLocalId(Guid Value);
    public readonly record struct ConventionFilteredOutId(Guid Value);
    public readonly record struct NonMatchingStructKey(int Value);
    public struct StructEndingWithIdNoValue { public int NotValue { get; set; } }
    public struct StructEndingWithIdNoCtor
    {
        public int Value { get; set; }
        private StructEndingWithIdNoCtor(int v) { Value = v; }
    }

    [Fact]
    public void RegisterByConvention_WithMixedAssemblyTypes_FiltersAbstractAndInterfaces()
    {
        SqlMapper.ResetTypeHandlers();
        var assembly = typeof(ConventionStrongIdDapperTests).Assembly;

        // Abstract and interface types implementing IStrongId must be filtered out
        DapperStrongIdRegistry.RegisterByConvention(assembly, t => t == typeof(AbstractConventionId) || t == typeof(IInterfaceConventionId));
        var absHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(AbstractConventionId));
        absHandler.Should().BeNull();
        var ifaceHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(IInterfaceConventionId));
        ifaceHandler.Should().BeNull();

        // LocalConventionId implements IStrongId<LocalConventionId, Guid> -> Strategy 1 registers StrongIdTypeHandler
        DapperStrongIdRegistry.RegisterByConvention(assembly, t => t == typeof(LocalConventionId));
        var localHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(LocalConventionId));
        localHandler.Should().NotBeNull();
        localHandler.Should().BeOfType<StrongIdTypeHandler<LocalConventionId, Guid>>();

        // Filter must exclude non-matching types
        var filteredOut = DapperTestHandlerLookup.GetRegisteredHandler(typeof(ConventionFilteredOutId));
        filteredOut.Should().BeNull();

        // When filter is null, struct without "Id" suffix must NOT be registered
        DapperStrongIdRegistry.RegisterByConvention(assembly);
        var noIdHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(NonMatchingStructKey));
        noIdHandler.Should().BeNull();

        // Struct ending with "Id" but without Value property must NOT be registered
        var noValHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(StructEndingWithIdNoValue));
        noValHandler.Should().BeNull();

        // Struct ending with "Id" but without matching constructor must NOT be registered
        var noCtorHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(StructEndingWithIdNoCtor));
        noCtorHandler.Should().BeNull();

        // Register with filter selecting NonMatchingStructKey
        DapperStrongIdRegistry.RegisterByConvention(assembly, t => t == typeof(NonMatchingStructKey));
        var customHandler = DapperTestHandlerLookup.GetRegisteredHandler(typeof(NonMatchingStructKey));
        customHandler.Should().NotBeNull();
    }
}
