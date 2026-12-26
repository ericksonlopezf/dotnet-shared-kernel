// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier1_FeatureCoverage;

public sealed class EntityIdentityFeatureTests
{
    private sealed class SampleGuidEntity(Guid id) : Entity<Guid>(id)
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class DerivedGuidEntity(Guid id) : Entity<Guid>(id);

    private sealed class SampleIntEntity(int id) : Entity<int>(id);

    private sealed class SampleStringEntity(string id) : Entity<string>(id);

    [Fact]
    public void GuidEntity_WithIdenticalIds_EvaluatesAsEqual()
    {
        var id = Guid.NewGuid();
        var entity1 = new SampleGuidEntity(id) { Name = "First" };
        var entity2 = new SampleGuidEntity(id) { Name = "Second" };

        entity1.Equals(entity2).Should().BeTrue();
        (entity1 == entity2).Should().BeTrue();
        (entity1 != entity2).Should().BeFalse();
        entity1.GetHashCode().Should().Be(entity2.GetHashCode());
    }

    [Fact]
    public void IntEntity_WithDifferentIds_EvaluatesAsNotEqual()
    {
        var entity1 = new SampleIntEntity(101);
        var entity2 = new SampleIntEntity(102);

        entity1.Equals(entity2).Should().BeFalse();
        (entity1 == entity2).Should().BeFalse();
        (entity1 != entity2).Should().BeTrue();
    }

    [Fact]
    public void StringEntity_WithIdenticalKeys_IsExactMatch()
    {
        var key = "SKU-ALPHA-99";
        var entity1 = new SampleStringEntity(key);
        var entity2 = new SampleStringEntity(key);

        entity1.Equals(entity2).Should().BeTrue();
        entity1.GetHashCode().Should().Be(entity2.GetHashCode());
    }

    [Fact]
    public void StronglyTypedId_InSalesOrderLine_ProvidesStrictIdentityEquality()
    {
        var orderId = Guid.NewGuid();
        var line1 = new OrderLine(1, orderId, "WIDGET-01", 19.99m, 2);
        var line2 = new OrderLine(1, orderId, "WIDGET-01", 29.99m, 5); // Different details, same identity
        var line3 = new OrderLine(2, orderId, "WIDGET-01", 19.99m, 2); // Different identity

        line1.Equals(line2).Should().BeTrue();
        line1.Equals(line3).Should().BeFalse();
        (line1 == line2).Should().BeTrue();
        (line1 != line3).Should().BeTrue();
    }

    [Fact]
    public void Entity_InHashSetAndDictionary_FunctionsAsReliableKey()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var e1 = new SampleGuidEntity(id1);
        var e1Duplicate = new SampleGuidEntity(id1);
        var e2 = new SampleGuidEntity(id2);

        var set = new HashSet<SampleGuidEntity> { e1 };
        set.Contains(e1Duplicate).Should().BeTrue();
        set.Add(e1Duplicate).Should().BeFalse(); // Duplicate identity rejected
        set.Add(e2).Should().BeTrue();
        set.Count.Should().Be(2);

        var dict = new Dictionary<SampleGuidEntity, string> { [e1] = "Primary" };
        dict[e1Duplicate].Should().Be("Primary");
    }

    [Fact]
    public void Entity_NullComparisonAndReflexivity_ConformToStandardContract()
    {
        var entity = new SampleGuidEntity(Guid.NewGuid());

        entity.Equals(entity).Should().BeTrue(); // Reflexivity
        entity.Equals(null).Should().BeFalse();
        (entity == null).Should().BeFalse();
        (null == entity).Should().BeFalse();

        SampleGuidEntity? null1 = null;
        SampleGuidEntity? null2 = null;
        (null1 == null2).Should().BeTrue();
        (null1 != null2).Should().BeFalse();
    }
}
