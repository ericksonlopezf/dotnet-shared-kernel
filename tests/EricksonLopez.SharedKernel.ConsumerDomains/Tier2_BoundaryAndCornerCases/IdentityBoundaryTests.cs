// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier2_BoundaryAndCornerCases;

public sealed class IdentityBoundaryTests
{
    private sealed class GuidEntity(Guid id) : Entity<Guid>(id);
    private sealed class IntEntity(int id) : Entity<int>(id);
    private sealed class LongEntity(long id) : Entity<long>(id);
    private sealed class StringEntity(string id) : Entity<string>(id);
    private sealed class SiblingGuidEntity(Guid id) : Entity<Guid>(id);

    [Fact]
    public void Entity_DefaultOrEmptyGuid_ThrowsArgumentException()
    {
        var act = () => new GuidEntity(Guid.Empty);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot be default*");
    }

    [Fact]
    public void Entity_DefaultOrZeroIntAndLong_ThrowsArgumentException()
    {
        var actInt = () => new IntEntity(0);
        actInt.Should().Throw<ArgumentException>()
            .WithMessage("*cannot be default*");

        var actLong = () => new LongEntity(0L);
        actLong.Should().Throw<ArgumentException>()
            .WithMessage("*cannot be default*");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   \t   ")]
    [InlineData("\r\n")]
    public void Entity_EmptyOrWhitespaceString_ThrowsArgumentException(string invalidId)
    {
        var act = () => new StringEntity(invalidId);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot be empty or whitespace*");
    }

    [Fact]
    public void Entity_StringWithNullCharacters_ThrowsArgumentException()
    {
        var injectionId = "order-id\0malicious-suffix";
        var act = () => new StringEntity(injectionId);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot contain null characters*");
    }

    [Fact]
    public void Entity_ExtremeLengthStringId_IsAcceptedAndPreserved()
    {
        var longKey = new string('A', 4096);
        var entity = new StringEntity(longKey);

        entity.Id.Should().Be(longKey);
        entity.Id.Length.Should().Be(4096);
    }

    [Fact]
    public void Entity_DifferentConcreteTypesWithSameId_EvaluateAsNotEqual()
    {
        var id = Guid.NewGuid();
        var entityA = new GuidEntity(id);
        var entityB = new SiblingGuidEntity(id);

        // Even though both have the identical Guid id, they are different concrete entity types
        entityA.Equals(entityB).Should().BeFalse();
        (entityA == entityB).Should().BeFalse();
    }
}
