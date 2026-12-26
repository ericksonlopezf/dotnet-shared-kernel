// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.Dapper.Tests.Fakes;
using Xunit;

namespace EricksonLopez.SharedKernel.Dapper.Tests;

public sealed class EntityIdTypeHandlerTests
{
    public readonly record struct InvoiceEntityId(Guid Value) : IEntityId<InvoiceEntityId>
    {
        public static InvoiceEntityId Create(Guid value) => new(value);

        public static InvoiceEntityId Parse(string s, IFormatProvider? provider) =>
            new(Guid.Parse(s, provider));

        public static bool TryParse(string? s, IFormatProvider? provider, out InvoiceEntityId result)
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

    [Fact]
    public void SetValue_WithNullParameter_ThrowsArgumentNullException()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();
        var id = InvoiceEntityId.Create(Guid.NewGuid());

        var act = () => handler.SetValue(null!, id);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("parameter");
    }

    [Fact]
    public void SetValue_WithValidEntityId_SetsGuidDbTypeAndRawValue()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();
        var guid = Guid.NewGuid();
        var id = InvoiceEntityId.Create(guid);
        var parameter = new FakeDbDataParameter();

        handler.SetValue(parameter, id);

        parameter.DbType.Should().Be(DbType.Guid);
        parameter.Value.Should().Be(guid);
    }

    [Fact]
    public void Parse_WithGuid_ReturnsEntityId()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();
        var guid = Guid.NewGuid();

        var parsed = handler.Parse(guid);

        parsed.Value.Should().Be(guid);
    }

    [Fact]
    public void Parse_WithValidGuidString_ReturnsEntityId()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();
        var guid = Guid.NewGuid();

        var parsed = handler.Parse(guid.ToString());

        parsed.Value.Should().Be(guid);
    }

    [Fact]
    public void Parse_WithSixteenByteArray_ReturnsEntityId()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();
        var guid = Guid.NewGuid();
        var bytes = guid.ToByteArray();

        var parsed = handler.Parse(bytes);

        parsed.Value.Should().Be(guid);
    }

    [Fact]
    public void Parse_WithInvalidInputs_ThrowsInvalidCastException()
    {
        var handler = new EntityIdTypeHandler<InvoiceEntityId>();

        var actNull = () => handler.Parse(null!);
        actNull.Should().Throw<InvalidCastException>()
            .WithMessage("Cannot convert null to InvoiceEntityId");

        var actDbNull = () => handler.Parse(DBNull.Value);
        actDbNull.Should().Throw<InvalidCastException>()
            .WithMessage($"Cannot convert {typeof(DBNull).FullName} to InvoiceEntityId");

        var actBadString = () => handler.Parse("not-a-guid");
        actBadString.Should().Throw<InvalidCastException>()
            .WithMessage($"Cannot convert {typeof(string).FullName} to InvoiceEntityId");

        var actShortBytes = () => handler.Parse(new byte[15]);
        actShortBytes.Should().Throw<InvalidCastException>()
            .WithMessage($"Cannot convert {typeof(byte[]).FullName} to InvoiceEntityId");

        var actInt = () => handler.Parse(42);
        actInt.Should().Throw<InvalidCastException>()
            .WithMessage($"Cannot convert {typeof(int).FullName} to InvoiceEntityId");
    }
}
