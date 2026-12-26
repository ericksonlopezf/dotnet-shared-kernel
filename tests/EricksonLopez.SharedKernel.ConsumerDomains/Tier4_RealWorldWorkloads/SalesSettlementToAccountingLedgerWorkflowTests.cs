// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier4_RealWorldWorkloads;

public sealed class SalesSettlementToAccountingLedgerWorkflowTests
{
    [Fact]
    public void SettleOrder_WithBalancedAmounts_PostsDoubleEntryJournal()
    {
        var tenantId = Guid.NewGuid();

        // 1. Sales order placed
        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine("CONSULTING-HR", 250.00m, 10);
        order.AddLine("TRAVEL-EXPENSE", 500.00m, 1);
        order.Confirm();

        var placedEvent = order.DrainDomainEvents().OfType<OrderPlacedDomainEvent>().Single();
        placedEvent.TotalAmount.Should().Be(3000.00m);

        // 2. Accounting reaction: create balanced journal entry
        var entry = JournalEntry.Create(JournalEntryId.New(), tenantId, $"SO-{placedEvent.OrderId}");

        // Debit: Accounts Receivable (1200)
        entry.AddDebit(new AccountCode("1200-AR"), placedEvent.TotalAmount, "Invoice for Sales Order");
        // Credit: Consulting Revenue (4100)
        entry.AddCredit(new AccountCode("4100-REV-CONSULTING"), 2500.00m, "Consulting fee");
        // Credit: Expense Reimbursement (4200)
        entry.AddCredit(new AccountCode("4200-REV-EXPENSE"), 500.00m, "Travel fee");

        entry.IsBalanced.Should().BeTrue();
        entry.TotalDebit.Should().Be(3000.00m);
        entry.TotalCredit.Should().Be(3000.00m);

        // 3. Post to general ledger
        entry.Post();
        entry.IsPosted.Should().BeTrue();

        var postedEvent = entry.DrainDomainEvents().OfType<JournalEntryPostedDomainEvent>().Single();
        postedEvent.BalancedAmount.Should().Be(3000.00m);
        postedEvent.LineCount.Should().Be(3);
    }

    [Fact]
    public void PostJournalEntry_WhenUnbalanced_ThrowsInvalidOperationException()
    {
        var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "INV-UNBALANCED");

        // Debit 1000, Credit only 900 -> Unbalanced by 100!
        entry.AddDebit(new AccountCode("1010-CASH"), 1000m);
        entry.AddCredit(new AccountCode("4010-REVENUE"), 900m);

        entry.IsBalanced.Should().BeFalse();

        Action act = () => entry.Post();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Double-entry invariant violated*");

        entry.IsPosted.Should().BeFalse();
    }

    [Fact]
    public void PostJournalEntry_WhenEmptyOrZeroAmount_ThrowsInvalidOperationException()
    {
        var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "INV-EMPTY");

        Action act = () => entry.Post();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Double-entry invariant violated*");
    }

    [Fact]
    public void PostingLine_WithInvalidDebitCreditCombination_ThrowsArgumentException()
    {
        var entryId = Guid.NewGuid();

        // Both debit and credit positive
        Action actBoth = () => { var _ = new PostingLine(1, entryId, new AccountCode("1000"), 100m, 100m, "Invalid"); };
        actBoth.Should().Throw<ArgumentException>()
            .WithMessage("*not both or neither*");

        // Both debit and credit zero
        Action actNeither = () => { var _ = new PostingLine(1, entryId, new AccountCode("1000"), 0m, 0m, "Invalid"); };
        actNeither.Should().Throw<ArgumentException>()
            .WithMessage("*not both or neither*");
    }

    [Fact]
    public void ModifyJournalEntry_AfterPosting_ThrowsInvalidOperationException()
    {
        var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "REF-CLOSED");
        entry.AddDebit(new AccountCode("1000"), 50m);
        entry.AddCredit(new AccountCode("2000"), 50m);
        entry.Post();

        Action actDebit = () => entry.AddDebit(new AccountCode("3000"), 10m);
        actDebit.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot add lines to an already posted journal entry*");

        Action actCredit = () => entry.AddCredit(new AccountCode("3000"), 10m);
        actCredit.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot add lines to an already posted journal entry*");
    }
}
