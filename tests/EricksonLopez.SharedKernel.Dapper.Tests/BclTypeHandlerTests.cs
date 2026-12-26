// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using Dapper;
using EricksonLopez.SharedKernel.Dapper.Tests.Fakes;
using Xunit;

namespace EricksonLopez.SharedKernel.Dapper.Tests;

[Collection("DapperRegistryTests")]
public sealed class BclTypeHandlerTests
{
    [Fact]
    public void DateOnlyTypeHandler_SetValue_SetsDateTypeAndValue()
    {
        var handler = new DateOnlyTypeHandler();
        var parameter = new FakeDbDataParameter();
        var date = new DateOnly(2026, 9, 1);

        handler.SetValue(parameter, date);

        Assert.Equal(DbType.Date, parameter.DbType);
        Assert.Equal(new DateTime(2026, 9, 1, 0, 0, 0), parameter.Value);
    }

    [Fact]
    public void DateOnlyTypeHandler_Parse_HandlesVariousTypes()
    {
        var handler = new DateOnlyTypeHandler();
        var expected = new DateOnly(2026, 9, 1);

        Assert.Equal(expected, handler.Parse(expected));
        Assert.Equal(expected, handler.Parse(new DateTime(2026, 9, 1, 15, 30, 0)));
        Assert.Equal(expected, handler.Parse("2026-09-01"));
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_SetValue_SetsDateTimeOffsetTypeAndValue()
    {
        var handler = new DateTimeOffsetTypeHandler();
        var parameter = new FakeDbDataParameter();
        var dto = new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.FromHours(-4));

        handler.SetValue(parameter, dto);

        Assert.Equal(DbType.DateTimeOffset, parameter.DbType);
        Assert.Equal(dto, parameter.Value);
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_Parse_NormalizesToUtcWhenGivenDateTime()
    {
        var handler = new DateTimeOffsetTypeHandler();
        var dt = new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Unspecified);

        var parsed = handler.Parse(dt);

        Assert.Equal(TimeSpan.Zero, parsed.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.Zero), parsed);
    }

    [Fact]
    public void TimeOnlyTypeHandler_SetValue_SetsTimeTypeAndValue()
    {
        var handler = new TimeOnlyTypeHandler();
        var parameter = new FakeDbDataParameter();
        var time = new TimeOnly(14, 30, 45);

        handler.SetValue(parameter, time);

        Assert.Equal(DbType.Time, parameter.DbType);
        Assert.Equal(new TimeSpan(14, 30, 45), parameter.Value);
    }

    [Fact]
    public void TimeOnlyTypeHandler_Parse_HandlesVariousTypes()
    {
        var handler = new TimeOnlyTypeHandler();
        var expected = new TimeOnly(14, 30, 45);

        Assert.Equal(expected, handler.Parse(expected));
        Assert.Equal(expected, handler.Parse(new TimeSpan(14, 30, 45)));
        Assert.Equal(expected, handler.Parse("14:30:45"));
        Assert.Throws<DataException>(() => handler.Parse("invalid-time-format"));
    }

    [Fact]
    public void DapperBclTypeHandlerRegistry_RegisterAll_ExecutesWithoutException()
    {
        DapperBclTypeHandlerRegistry.RegisterAll();

        Assert.True(IsTypeHandlerRegistered(typeof(DateOnly)));
        Assert.True(IsTypeHandlerRegistered(typeof(DateTimeOffset)));
        Assert.True(IsTypeHandlerRegistered(typeof(TimeOnly)));
    }

    private static bool IsTypeHandlerRegistered(Type type)
    {
        var field = typeof(SqlMapper).GetField("typeHandlers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (field?.GetValue(null) is System.Collections.IDictionary dict)
        {
            return dict.Contains(type);
        }
        return false;
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_WithNullUtcLocalAndOffsets_HandlesAllBranches()
    {
        var handler = new DateTimeOffsetTypeHandler();
        Assert.Throws<ArgumentNullException>(() => handler.SetValue(null!, DateTimeOffset.UtcNow));
        var exNull = Assert.Throws<DataException>(() => handler.Parse(null!));
        Assert.Equal("Cannot map null database value to non-nullable DateTimeOffset.", exNull.Message);
        var exDbNull = Assert.Throws<DataException>(() => handler.Parse(DBNull.Value));
        Assert.Equal("Cannot map null database value to non-nullable DateTimeOffset.", exDbNull.Message);

        var utcDt = new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);
        var localDt = new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Local);
        Assert.Equal(TimeSpan.Zero, handler.Parse(utcDt).Offset);
        Assert.Equal(TimeSpan.Zero, handler.Parse(localDt).Offset);

        var dto = new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.FromHours(2));
        Assert.Equal(dto, handler.Parse(dto));

        var stringDate = "2026-09-01T12:00:00+00:00";
        Assert.Equal(DateTimeOffset.Parse(stringDate, System.Globalization.CultureInfo.InvariantCulture), handler.Parse(stringDate));
    }

    [Fact]
    public void DateOnlyTypeHandler_WithNullDbNullAndValidValues_HandlesAllBranches()
    {
        var handler = new DateOnlyTypeHandler();
        Assert.Throws<ArgumentNullException>(() => handler.SetValue(null!, new DateOnly(2026, 9, 1)));
        var exNull = Assert.Throws<DataException>(() => handler.Parse(null!));
        Assert.Equal("Cannot map null database value to non-nullable DateOnly.", exNull.Message);
        var exDbNull = Assert.Throws<DataException>(() => handler.Parse(DBNull.Value));
        Assert.Equal("Cannot map null database value to non-nullable DateOnly.", exDbNull.Message);

        // Object converting to DateTime
        object dtObj = "2026/09/01";
        Assert.Equal(new DateOnly(2026, 9, 1), handler.Parse(dtObj));
    }

    [Fact]
    public void TimeOnlyTypeHandler_WithNullDbNullAndDateTime_HandlesAllBranches()
    {
        var handler = new TimeOnlyTypeHandler();
        Assert.Throws<ArgumentNullException>(() => handler.SetValue(null!, new TimeOnly(12, 0)));
        var exNull = Assert.Throws<DataException>(() => handler.Parse(null!));
        Assert.Equal("Cannot convert value of type 'null' to TimeOnly.", exNull.Message);
        var exDbNull = Assert.Throws<DataException>(() => handler.Parse(DBNull.Value));
        Assert.Equal($"Cannot convert value of type '{typeof(DBNull).FullName}' to TimeOnly.", exDbNull.Message);

        var dt = new DateTime(2026, 9, 1, 14, 30, 45);
        Assert.Equal(new TimeOnly(14, 30, 45), handler.Parse(dt));
    }

    [Fact]
    public void DapperStrongIdRegistry_RegisterFromAssemblies_Guards()
    {
        Assert.Throws<ArgumentNullException>(() => DapperStrongIdRegistry.RegisterFromAssemblies(null!));
        // Array with null assembly entry should be skipped safely
        var exception = Record.Exception(() => DapperStrongIdRegistry.RegisterFromAssemblies(new System.Reflection.Assembly[] { null! }));
        Assert.Null(exception);
    }

    private sealed class CustomDateTimeStringObject(string text)
    {
        public override string ToString() => text;
    }

    private sealed class CustomConvertibleDate(DateTime value) : IConvertible
    {
        public TypeCode GetTypeCode() => TypeCode.Object;
        public bool ToBoolean(IFormatProvider? provider) => throw new InvalidCastException();
        public byte ToByte(IFormatProvider? provider) => throw new InvalidCastException();
        public char ToChar(IFormatProvider? provider) => throw new InvalidCastException();
        public DateTime ToDateTime(IFormatProvider? provider) => value;
        public decimal ToDecimal(IFormatProvider? provider) => throw new InvalidCastException();
        public double ToDouble(IFormatProvider? provider) => throw new InvalidCastException();
        public short ToInt16(IFormatProvider? provider) => throw new InvalidCastException();
        public int ToInt32(IFormatProvider? provider) => throw new InvalidCastException();
        public long ToInt64(IFormatProvider? provider) => throw new InvalidCastException();
        public sbyte ToSByte(IFormatProvider? provider) => throw new InvalidCastException();
        public float ToSingle(IFormatProvider? provider) => throw new InvalidCastException();
        public string ToString(IFormatProvider? provider) => value.ToString(provider);
        public object ToType(Type conversionType, IFormatProvider? provider) => throw new InvalidCastException();
        public ushort ToUInt16(IFormatProvider? provider) => throw new InvalidCastException();
        public uint ToUInt32(IFormatProvider? provider) => throw new InvalidCastException();
        public ulong ToUInt64(IFormatProvider? provider) => throw new InvalidCastException();
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_Parse_WithOffsetLessString_NormalizesToUtc()
    {
        var handler = new DateTimeOffsetTypeHandler();

        var parsed = handler.Parse("2026-09-01 12:00:00");

        Assert.Equal(TimeSpan.Zero, parsed.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.Zero), parsed);
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_Parse_WithExplicitOffsetString_PreservesOffset()
    {
        var handler = new DateTimeOffsetTypeHandler();

        var minusFour = handler.Parse("2026-09-01T12:00:00-04:00");
        Assert.Equal(TimeSpan.FromHours(-4), minusFour.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.FromHours(-4)), minusFour);

        var plusTwo = handler.Parse("2026-09-01T12:00:00+02:00");
        Assert.Equal(TimeSpan.FromHours(2), plusTwo.Offset);
    }

    [Fact]
    public void DateTimeOffsetTypeHandler_Parse_WithNonStringObject_UsesToStringFallback()
    {
        var handler = new DateTimeOffsetTypeHandler();

        var parsed = handler.Parse(new CustomDateTimeStringObject("2026-09-01 12:00:00"));

        Assert.Equal(TimeSpan.Zero, parsed.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.Zero), parsed);
    }

    [Fact]
    public void DateOnlyTypeHandler_Parse_WithConvertibleObjectAndInvalidString_HandlesFallback()
    {
        var handler = new DateOnlyTypeHandler();

        var parsed = handler.Parse(new CustomConvertibleDate(new DateTime(2026, 9, 1, 8, 30, 0)));
        Assert.Equal(new DateOnly(2026, 9, 1), parsed);

        Assert.Throws<FormatException>(() => handler.Parse("not-a-valid-date"));
    }
}
