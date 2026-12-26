// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Accounting;

public sealed record JournalEntryDraftedDomainEvent(
    JournalEntryId EntryId,
    Guid TenantId,
    string ReferenceNumber
) : DomainEvent;

public sealed record JournalEntryPostedDomainEvent(
    JournalEntryId EntryId,
    Guid TenantId,
    string ReferenceNumber,
    decimal BalancedAmount,
    int LineCount
) : DomainEvent;
