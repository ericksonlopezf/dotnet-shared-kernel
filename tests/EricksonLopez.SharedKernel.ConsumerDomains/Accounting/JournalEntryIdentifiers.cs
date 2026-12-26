// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Accounting;

public readonly record struct JournalEntryId(Guid Value) : IEquatable<JournalEntryId>
{
    public static JournalEntryId New() => new(Guid.NewGuid());
    public static JournalEntryId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(JournalEntryId id) => id.Value;
    public static explicit operator JournalEntryId(Guid value) => new(value);
}

public readonly record struct AccountCode(string Value) : IEquatable<AccountCode>
{
    public override string ToString() => Value;

    public static implicit operator string(AccountCode code) => code.Value;
    public static explicit operator AccountCode(string value) => new(value);
}
