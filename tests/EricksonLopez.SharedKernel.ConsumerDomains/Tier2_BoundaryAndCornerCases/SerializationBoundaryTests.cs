// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier2_BoundaryAndCornerCases;

public sealed class SerializationBoundaryTests
{
    [Fact]
    public void SalesDomainEvent_JsonRoundtrip_PreservesAllDomainFields()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var originalEvent = new OrderPlacedDomainEvent(orderId, tenantId, customer, 149.99m, 4);

        var json = JsonSerializer.Serialize(originalEvent);
        var deserialized = JsonSerializer.Deserialize<OrderPlacedDomainEvent>(json);

        deserialized.Should().NotBeNull();
        deserialized!.OrderId.Should().Be(orderId);
        deserialized.TenantId.Should().Be(tenantId);
        deserialized.Customer.Should().Be(customer);
        deserialized.TotalAmount.Should().Be(149.99m);
        deserialized.LineCount.Should().Be(4);
        deserialized.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void DomainEvent_SpecialCharactersAndUnicodeInPayload_PreservedFaithfully()
    {
        var orderId = OrderId.New();
        var complexReason = "Cancelled due to customer request: 🚀 «café & naïve» \u00A9 2026 \t\r\n";

        var originalEvent = new OrderCancelledDomainEvent(orderId, complexReason);

        var json = JsonSerializer.Serialize(originalEvent);
        var deserialized = JsonSerializer.Deserialize<OrderCancelledDomainEvent>(json);

        deserialized.Should().NotBeNull();
        deserialized!.OrderId.Should().Be(orderId);
        deserialized.Reason.Should().Be(complexReason);
    }

    [Fact]
    public void InventoryEvents_JsonRoundtrip_PreservesCorrelationAndAmounts()
    {
        var itemId = InventoryItemId.New();
        var correlationId = Guid.NewGuid();

        var reservedEvent = new StockReservedDomainEvent(itemId, "SKU-TEST-99", 15, correlationId);

        var json = JsonSerializer.Serialize(reservedEvent);
        var deserialized = JsonSerializer.Deserialize<StockReservedDomainEvent>(json);

        deserialized.Should().NotBeNull();
        deserialized!.ItemId.Should().Be(itemId);
        deserialized.Sku.Should().Be("SKU-TEST-99");
        deserialized.QuantityReserved.Should().Be(15);
        deserialized.CorrelationId.Should().Be(correlationId);
    }

    [Fact]
    public void AccountingEvents_JsonRoundtrip_PreservesDecimalPrecision()
    {
        var entryId = JournalEntryId.New();
        var tenantId = Guid.NewGuid();
        const decimal balancedAmount = 1234567.8901m;

        var postedEvent = new JournalEntryPostedDomainEvent(entryId, tenantId, "REF-2026-X", balancedAmount, 2);

        var json = JsonSerializer.Serialize(postedEvent);
        var deserialized = JsonSerializer.Deserialize<JournalEntryPostedDomainEvent>(json);

        deserialized.Should().NotBeNull();
        deserialized!.EntryId.Should().Be(entryId);
        deserialized.TenantId.Should().Be(tenantId);
        deserialized.ReferenceNumber.Should().Be("REF-2026-X");
        deserialized.BalancedAmount.Should().Be(balancedAmount);
        deserialized.LineCount.Should().Be(2);
    }

    [Fact]
    public void DomainEvent_PayloadContainsLegacyAliases_InDefaultJson()
    {
        var evt = new OrderCancelledDomainEvent(OrderId.New(), "Standard Cancellation");
        var json = JsonSerializer.Serialize(evt);

        // Standard serialization without modifiers serializes Id, OccurredAt, EventId, and OccurredOn
        json.Should().Contain("\"Id\"");
        json.Should().Contain("\"OccurredAt\"");
        json.Should().Contain("\"EventId\"");
        json.Should().Contain("\"OccurredOn\"");
    }
}
