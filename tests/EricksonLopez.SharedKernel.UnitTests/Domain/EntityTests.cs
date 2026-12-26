// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.UnitTests.Common;
using FsCheck;
using FsCheck.Xunit;
using Xunit;

namespace EricksonLopez.SharedKernel.UnitTests.Domain;

public class EntityTests
{
    private class TestEntity : Entity<Guid>
    {
        public TestEntity(Guid id) : base(id)
        {
        }
    }

    private class OtherTestEntity : Entity<Guid>
    {
        public OtherTestEntity(Guid id) : base(id)
        {
        }
    }

    private class IntEntity : Entity<int>
    {
        public IntEntity(int id) : base(id)
        {
        }
    }

    private class StringEntity : Entity<string>
    {
        public StringEntity(string id) : base(id)
        {
        }
    }

    private readonly record struct StronglyTypedId(Guid Value) : IStrongId<StronglyTypedId, Guid>
    {
        public static string PrimitiveName => nameof(StronglyTypedId);
        public bool IsDefault => Value == Guid.Empty;
        public static StronglyTypedId Empty => new(Guid.Empty);
        public static StronglyTypedId Create() => new(Guid.NewGuid());
        public static StronglyTypedId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out StronglyTypedId result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    private class StronglyTypedEntity : Entity<StronglyTypedId>
    {
        public StronglyTypedEntity(StronglyTypedId id) : base(id)
        {
        }
    }

    private class DerivedTestEntity : TestEntity
    {
        public DerivedTestEntity(Guid id) : base(id) { }
    }

    #region Constructor & Guard Validation

    [Fact]
    public void Constructor_WithValidId_SetsIdProperty()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity(id);

        entity.Id.Should().Be(id);
    }

    [Fact]
    public void Constructor_WithDefaultGuid_ThrowsArgumentException()
    {
        var act = () => new TestEntity(Guid.Empty);

        var ex = act.Should().Throw<ArgumentException>()
            .WithParameterName("id")
            .Which;

        ex.Message.Should().Contain("Entity identity cannot be default.");
    }

    [Fact]
    public void Constructor_WithDefaultInt_ThrowsArgumentException()
    {
        var act = () => new IntEntity(0);

        var ex = act.Should().Throw<ArgumentException>()
            .WithParameterName("id")
            .Which;

        ex.Message.Should().Contain("Entity identity cannot be default.");
    }

    [Fact]
    public void Constructor_WithNullReference_ThrowsArgumentException()
    {
        var act = () => new StringEntity(null!);

        var ex = act.Should().Throw<ArgumentException>()
            .WithParameterName("id")
            .Which;

        ex.Message.Should().Contain("Entity identity cannot be default.");
    }

    [Fact]
    public void Constructor_WithDefaultStronglyTypedId_ThrowsArgumentException()
    {
        var act = () => new StronglyTypedEntity(default);

        var ex = act.Should().Throw<ArgumentException>()
            .WithParameterName("id")
            .Which;

        ex.Message.Should().Contain("Entity identity cannot be default.");
    }

    [Fact]
    public void Constructor_WithEmptyString_ThrowsArgumentException()
    {
        Action act = () => { _ = new StringEntity(string.Empty); };

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Entity identity cannot be empty or whitespace.*");
    }

    [Fact]
    public void Constructor_WithWhitespaceString_ThrowsArgumentException()
    {
        Action act = () => { _ = new StringEntity("   "); };

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Entity identity cannot be empty or whitespace.*");
    }

    #endregion

    #region Equality & HashCode

    [Fact]
    public void Equals_WithSameIdAndType_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        entity1.Equals(entity2).Should().BeTrue();
        entity1.Equals((object)entity2).Should().BeTrue();
        (entity1 == entity2).Should().BeTrue();
        (entity1 != entity2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithSameReference_ReturnsTrue()
    {
        var entity = new TestEntity(Guid.NewGuid());

        entity.Equals(entity).Should().BeTrue();
        entity.Equals((object)entity).Should().BeTrue();
        (entity == entity).Should().BeTrue();
        (entity != entity).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentId_ReturnsFalse()
    {
        var entity1 = new TestEntity(Guid.NewGuid());
        var entity2 = new TestEntity(Guid.NewGuid());

        entity1.Equals(entity2).Should().BeFalse();
        entity1.Equals((object)entity2).Should().BeFalse();
        (entity1 == entity2).Should().BeFalse();
        (entity1 != entity2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithNull_ReturnsFalse()
    {
        var entity = new TestEntity(Guid.NewGuid());
        Entity<Guid>? nullEntity = null;
        object? nullObj = null;

        entity.Equals(nullEntity).Should().BeFalse();
        entity.Equals(nullObj).Should().BeFalse();
        (entity == null).Should().BeFalse();
        (null == entity).Should().BeFalse();
        (entity != null).Should().BeTrue();
        (null != entity).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentType_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new OtherTestEntity(id);

        entity1.Equals(entity2).Should().BeFalse();
        entity1.Equals((object)entity2).Should().BeFalse();
        (entity1.GetHashCode() == entity2.GetHashCode()).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentObjectType_ReturnsFalse()
    {
        var entity = new TestEntity(Guid.NewGuid());
        entity.Equals(new object()).Should().BeFalse();
        entity.Equals("string object").Should().BeFalse();
    }

    [Fact]
    public void Equals_DerivedType_ReturnsFalse_BecauseDomainDoesNotUnwrapProxies()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity(id);
        var derivedEntity = new DerivedTestEntity(id);

        entity.Equals(derivedEntity).Should().BeFalse(
            because: "a derived type is a different concrete type — GetType() != GetType() of base");
        derivedEntity.Equals(entity).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithNullOperands_ReturnsTrue()
    {
        TestEntity? entity1 = null;
        TestEntity? entity2 = null;

        (entity1 == entity2).Should().BeTrue();
        (entity1 != entity2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithOneNullOperand_ReturnsFalse()
    {
        TestEntity? entity1 = new TestEntity(Guid.NewGuid());
        TestEntity? entity2 = null;

        (entity1 == entity2).Should().BeFalse();
        (entity1 != entity2).Should().BeTrue();
        (entity2 == entity1).Should().BeFalse();
        (entity2 != entity1).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithStronglyTypedId_WorksCorrectly()
    {
        var rawId = Guid.NewGuid();
        var id = new StronglyTypedId(rawId);
        var entity1 = new StronglyTypedEntity(id);
        var entity2 = new StronglyTypedEntity(id);
        var entity3 = new StronglyTypedEntity(new StronglyTypedId(Guid.NewGuid()));

        entity1.Equals(entity2).Should().BeTrue();
        (entity1 == entity2).Should().BeTrue();
        (entity1 != entity2).Should().BeFalse();

        entity1.Equals(entity3).Should().BeFalse();
        (entity1 == entity3).Should().BeFalse();
        (entity1 != entity3).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithStringEntity_WorksCorrectly()
    {
        var entity1 = new StringEntity(TestValues.Strings.EntityIdString);
        var entity2 = new StringEntity(TestValues.Strings.EntityIdString);
        var entity3 = new StringEntity(TestValues.Strings.AlternativeEntityIdString);

        entity1.Equals(entity2).Should().BeTrue();
        (entity1 == entity2).Should().BeTrue();
        (entity1 != entity2).Should().BeFalse();

        entity1.Equals(entity3).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameIdAndType_ReturnsSameValue()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        entity1.GetHashCode().Should().Be(entity2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentTypeButSameId_ReturnsDifferentValue()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new OtherTestEntity(id);

        entity1.GetHashCode().Should().NotBe(entity2.GetHashCode());
    }

    [Fact]
    public void Collection_HashSet_ShouldContainEntity_WhenAdded()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        var set = new HashSet<TestEntity> { entity1 };

        set.Contains(entity2).Should().BeTrue();
    }

    #endregion

    #region Mathematical Equality Properties (Symmetry & Transitivity)

    [Fact]
    public void Equals_WhenSymmetric_MaintainsMathematicalSymmetry()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        entity1.Equals(entity2).Should().Be(entity2.Equals(entity1));

        var entity3 = new TestEntity(Guid.NewGuid());
        entity1.Equals(entity3).Should().Be(entity3.Equals(entity1));
    }

    [Fact]
    public void Equals_WhenTransitive_MaintainsMathematicalTransitivity()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);
        var entity3 = new TestEntity(id);

        entity1.Equals(entity2).Should().BeTrue();
        entity2.Equals(entity3).Should().BeTrue();
        entity1.Equals(entity3).Should().BeTrue();
    }

    #endregion

    #region Interface Contracts

    [Fact]
    public void IEntity_PolymorphicAccess_ExposesIdCorrectly()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity(id);

        IEntity<Guid> ientity = entity;
        ientity.Id.Should().Be(id);
    }

    #endregion

    [Fact]
    public void Constructor_WithStringContainingNullChar_ThrowsArgumentException()
    {
        Action act = () => { _ = new StringEntity("usr_\0_123"); };
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Entity identity cannot contain null characters.*");
    }

    private class SubclassTestEntity : TestEntity
    {
        public SubclassTestEntity(Guid id) : base(id) { }
    }

    [Fact]
    public void Equals_WithSubclassOrProxyType_ReturnsFalse_EnforcingAdr015DirectTypeEquality()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity(id);
        var subclass = new SubclassTestEntity(id);

        entity.Equals(subclass).Should().BeFalse(
            because: "ADR-015 prohibits dynamic proxy type disguise hooks; equality strictly checks GetType()");
        subclass.Equals(entity).Should().BeFalse();
        (entity == subclass).Should().BeFalse();
        (subclass == entity).Should().BeFalse();
        entity.GetHashCode().Should().NotBe(subclass.GetHashCode());
    }

    [Fact]
    public void OperatorEquality_WhenRightIsNullAndLeftIsNotNull_ReturnsFalse()
    {
        TestEntity left = new TestEntity(Guid.NewGuid());
        TestEntity? right = null;

        (left == right).Should().BeFalse();
        (right == left).Should().BeFalse();
    }

    private readonly record struct EntityIdWrapper(Guid Value) : IEntityId<EntityIdWrapper>
    {
        public bool IsEmpty => Value == Guid.Empty;
        public static EntityIdWrapper Empty => new(Guid.Empty);
        public static EntityIdWrapper New() => new(Guid.CreateVersion7());
        public static EntityIdWrapper Create(Guid value) => new(value);
        public static EntityIdWrapper Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));
        public static bool TryParse(string? s, IFormatProvider? provider, out EntityIdWrapper result)
        {
            if (Guid.TryParse(s, out var guid))
            {
                result = new EntityIdWrapper(guid);
                return true;
            }

            result = default;
            return false;
        }
    }

    private sealed class TransientEntityIdEntity : Entity<EntityIdWrapper>
    {
        public TransientEntityIdEntity()
        {
        }

        public TransientEntityIdEntity(EntityIdWrapper id) : base(id)
        {
        }
    }

    private sealed class TransientGuidEntity : Entity<Guid>
    {
        public TransientGuidEntity()
        {
        }
    }

    [Fact]
    public void Equals_WhenBothEntitiesHaveEmptyIEntityId_ReturnsFalseForDistinctInstancesAndTrueForSameReference()
    {
        var first = new TransientEntityIdEntity();
        var second = new TransientEntityIdEntity();
        var persisted = new TransientEntityIdEntity(EntityIdWrapper.New());

        first.Id.IsEmpty.Should().BeTrue();
        second.Id.IsEmpty.Should().BeTrue();

        first.Equals(first).Should().BeTrue();
        (first == first).Should().BeTrue();

        first.Equals(second).Should().BeFalse();
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();

        first.Equals(persisted).Should().BeFalse();
        persisted.Equals(first).Should().BeFalse();
    }

    [Fact]
    public void Equals_WhenBothEntitiesHaveDefaultGuid_ReturnsFalseForDistinctInstances()
    {
        var first = new TransientGuidEntity();
        var second = new TransientGuidEntity();

        first.Equals(second).Should().BeFalse();
        (first == second).Should().BeFalse();
        first.Equals(first).Should().BeTrue();
    }

    private readonly record struct MinimalEntityId(Guid Value) : IEntityId;

    [Fact]
    public void IEntityId_DefaultInterfaceMembers_ReflectUnderlyingGuidState()
    {
        IEntityId minimalEmpty = new MinimalEntityId(Guid.Empty);
        minimalEmpty.IsEmpty.Should().BeTrue();
        minimalEmpty.IsDefault.Should().BeTrue();

        IEntityId minimalPopulated = new MinimalEntityId(Guid.NewGuid());
        minimalPopulated.IsEmpty.Should().BeFalse();
        minimalPopulated.IsDefault.Should().BeFalse();

        IEntityId emptyId = EntityIdWrapper.Empty;
        emptyId.Value.Should().Be(Guid.Empty);
        emptyId.IsEmpty.Should().BeTrue();
        emptyId.IsDefault.Should().BeTrue();

        var guid = Guid.NewGuid();
        IEntityId populatedId = EntityIdWrapper.Create(guid);
        populatedId.Value.Should().Be(guid);
        populatedId.IsEmpty.Should().BeFalse();
        populatedId.IsDefault.Should().BeFalse();
    }

    private sealed class TransientStringEntity : Entity<string>
    {
        public TransientStringEntity() { }
        public TransientStringEntity(string id) : base(id) { }
        public static TransientStringEntity CreateWithWhitespaceInit() => new() { Id = "   " };
    }

    [Fact]
    public void Equals_WithTransientWhitespaceOrUnicodeStringId_EnforcesIdentityInvariants()
    {
        var whitespace = TransientStringEntity.CreateWithWhitespaceInit();
        var valid = new TransientStringEntity("id-1");
        whitespace.Equals(valid).Should().BeFalse();
        valid.Equals(whitespace).Should().BeFalse();

        var transientNull = new TransientStringEntity();
        transientNull.Equals(valid).Should().BeFalse();

        const string unicodeId = "usr-🚀-\u202Ertl\u202C-é";
        var u1 = new StringEntity(unicodeId);
        var u2 = new StringEntity(unicodeId);
        u1.Equals(u2).Should().BeTrue();
        u1.GetHashCode().Should().Be(u2.GetHashCode());
    }

    [Property]
    public Property Equals_ForGuidEntities_SatisfiesSymmetryAndHashCodeInvariant(Guid rawId)
    {
        if (rawId == Guid.Empty)
            return false.When(false);

        var e1 = new TestEntity(rawId);
        var e2 = new TestEntity(rawId);

        bool holds = e1.Equals(e2) &&
                     e2.Equals(e1) &&
                     (e1 == e2) &&
                     !(e1 != e2) &&
                     e1.GetHashCode() == e2.GetHashCode();

        return holds.ToProperty();
    }
}
