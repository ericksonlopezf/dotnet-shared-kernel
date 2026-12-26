// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Identity;

[Table("user_roles", Schema = "identity")]
public sealed class UserRole : Entity<string>
{
    [Column("user_id")]
    public Guid UserId { get; }

    [Column("role_name")]
    public string RoleName => Id;

    [Column("assigned_at")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset AssignedAt { get; }

    public UserRole(string roleName, Guid userId, DateTimeOffset? assignedAt = null)
        : base(roleName?.Trim().ToUpperInvariant()!)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        UserId = userId;
        AssignedAt = assignedAt ?? OperationTimeContext.CurrentOrUtcNow();
    }
}
