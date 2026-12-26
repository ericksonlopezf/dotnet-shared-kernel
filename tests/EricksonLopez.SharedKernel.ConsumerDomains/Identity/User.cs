// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Identity;

[Table("users", Schema = "identity")]
[TenantScoped]
public sealed class User : AggregateRoot<UserId>
{
    private const int MaxFailedAttempts = 5;
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly List<UserRole> _roles = [];

    [Column("tenant_id")]
    public TenantId TenantId { get; }

    [Column("email")]
    public string Email { get; }

    [Column("username")]
    public string Username { get; }

    [Column("is_active")]
    public bool IsActive { get; private set; }

    [Column("failed_login_attempts")]
    public int FailedLoginAttempts { get; private set; }

    [Column("is_locked_out")]
    public bool IsLockedOut => FailedLoginAttempts >= MaxFailedAttempts;

    [Column("created_at")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<UserRole> Roles => _roles.AsReadOnly();

    private User(UserId id, TenantId tenantId, string email, string username, DateTimeOffset createdAt)
        : base(id)
    {
        if (tenantId.Value == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(email) || !EmailRegex.IsMatch(email))
            throw new ArgumentException("Invalid email format.", nameof(email));
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username cannot be empty.", nameof(username));

        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        Username = username.Trim();
        IsActive = true;
        FailedLoginAttempts = 0;
        CreatedAt = createdAt;
    }

    public static User Register(UserId id, TenantId tenantId, string email, string username, DateTimeOffset? createdAt = null)
    {
        var timestamp = createdAt ?? OperationTimeContext.CurrentOrUtcNow();
        var user = new User(id, tenantId, email, username, timestamp);
        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, tenantId, user.Email, user.Username));
        return user;
    }

    public void AssignRole(string roleName)
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot assign roles to an inactive user.");

        var normalizedRole = roleName?.Trim().ToUpperInvariant()
            ?? throw new ArgumentException("Role name cannot be empty.", nameof(roleName));

        if (_roles.Any(r => r.RoleName == normalizedRole))
            return; // Idempotent

        var role = new UserRole(normalizedRole, Id.Value);
        _roles.Add(role);

        RaiseDomainEvent(new RoleAssignedDomainEvent(Id, normalizedRole));
    }

    public void RecordFailedLogin()
    {
        if (IsLockedOut)
            return;

        FailedLoginAttempts++;

        if (IsLockedOut)
        {
            RaiseDomainEvent(new UserLockedOutDomainEvent(Id, FailedLoginAttempts, OperationTimeContext.CurrentOrUtcNow()));
        }
    }

    public void Unlock()
    {
        if (FailedLoginAttempts == 0)
            return;

        FailedLoginAttempts = 0;
        RaiseDomainEvent(new UserUnlockedDomainEvent(Id, OperationTimeContext.CurrentOrUtcNow()));
    }

    public void Deactivate(string reason)
    {
        if (!IsActive)
            return;

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Deactivation reason must be specified.", nameof(reason));

        IsActive = false;
        RaiseDomainEvent(new UserDeactivatedDomainEvent(Id, reason.Trim()));
    }
}
