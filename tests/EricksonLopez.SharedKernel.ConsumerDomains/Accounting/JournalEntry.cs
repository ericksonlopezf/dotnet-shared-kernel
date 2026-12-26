// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Accounting;

[Table("journal_entries", Schema = "accounting")]
[TenantScoped]
public sealed class JournalEntry : AggregateRoot<JournalEntryId>
{
    private readonly List<PostingLine> _lines = [];

    [Column("tenant_id")]
    public Guid TenantId { get; }

    [Column("reference_number")]
    public string ReferenceNumber { get; }

    [Column("posting_date")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset PostingDate { get; }

    [Column("is_posted")]
    public bool IsPosted { get; private set; }

    public IReadOnlyList<PostingLine> Lines => _lines.AsReadOnly();

    public decimal TotalDebit => _lines.Sum(l => l.Debit);
    public decimal TotalCredit => _lines.Sum(l => l.Credit);

    public bool IsBalanced => _lines.Count > 0 && TotalDebit == TotalCredit && TotalDebit > 0;

    private JournalEntry(JournalEntryId id, Guid tenantId, string referenceNumber, DateTimeOffset postingDate)
        : base(id)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(referenceNumber))
            throw new ArgumentException("Reference number cannot be empty.", nameof(referenceNumber));

        TenantId = tenantId;
        ReferenceNumber = referenceNumber.Trim().ToUpperInvariant();
        PostingDate = postingDate;
        IsPosted = false;
    }

    public static JournalEntry Create(JournalEntryId id, Guid tenantId, string referenceNumber, DateTimeOffset? postingDate = null)
    {
        var timestamp = postingDate ?? OperationTimeContext.CurrentOrUtcNow();
        var entry = new JournalEntry(id, tenantId, referenceNumber, timestamp);
        entry.RaiseDomainEvent(new JournalEntryDraftedDomainEvent(id, tenantId, entry.ReferenceNumber));
        return entry;
    }

    public void AddDebit(AccountCode account, decimal amount, string description = "")
    {
        if (IsPosted)
            throw new InvalidOperationException("Cannot add lines to an already posted journal entry.");

        var lineId = _lines.Count + 1;
        var line = new PostingLine(lineId, Id.Value, account, amount, 0m, description);
        _lines.Add(line);
    }

    public void AddCredit(AccountCode account, decimal amount, string description = "")
    {
        if (IsPosted)
            throw new InvalidOperationException("Cannot add lines to an already posted journal entry.");

        var lineId = _lines.Count + 1;
        var line = new PostingLine(lineId, Id.Value, account, 0m, amount, description);
        _lines.Add(line);
    }

    public void Post()
    {
        if (IsPosted)
            throw new InvalidOperationException("Journal entry is already posted.");

        if (!IsBalanced)
            throw new InvalidOperationException($"Double-entry invariant violated: Total debits ({TotalDebit}) must equal total credits ({TotalCredit}) and be greater than 0.");

        IsPosted = true;
        RaiseDomainEvent(new JournalEntryPostedDomainEvent(Id, TenantId, ReferenceNumber, TotalDebit, _lines.Count));
    }
}
