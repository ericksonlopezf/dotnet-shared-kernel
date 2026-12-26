// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Accounting;

[Table("posting_lines", Schema = "accounting")]
public sealed class PostingLine : Entity<int>
{
    [Column("journal_entry_id")]
    public Guid JournalEntryId { get; }

    [Column("account_code")]
    public AccountCode Account { get; }

    [Column("debit")]
    public decimal Debit { get; }

    [Column("credit")]
    public decimal Credit { get; }

    [Column("description")]
    public string Description { get; }

    public PostingLine(int lineId, Guid journalEntryId, AccountCode account, decimal debit, decimal credit, string description)
        : base(lineId)
    {
        if (journalEntryId == Guid.Empty)
            throw new ArgumentException("JournalEntryId cannot be empty.", nameof(journalEntryId));
        if (string.IsNullOrWhiteSpace(account.Value))
            throw new ArgumentException("Account cannot be empty.", nameof(account));
        if (debit < 0 || credit < 0)
            throw new ArgumentException("Debit and Credit amounts must be non-negative.");
        if ((debit == 0 && credit == 0) || (debit > 0 && credit > 0))
            throw new ArgumentException("A posting line must have either a positive debit or positive credit, not both or neither.");

        JournalEntryId = journalEntryId;
        Account = account;
        Debit = debit;
        Credit = credit;
        Description = description ?? string.Empty;
    }
}
