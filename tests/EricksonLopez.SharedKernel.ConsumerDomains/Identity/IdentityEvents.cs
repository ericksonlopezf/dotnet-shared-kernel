// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Identity;

public sealed record UserRegisteredDomainEvent(
    UserId UserId,
    TenantId TenantId,
    string Email,
    string Username
) : DomainEvent;

public sealed record RoleAssignedDomainEvent(
    UserId UserId,
    string Role
) : DomainEvent;

public sealed record UserLockedOutDomainEvent(
    UserId UserId,
    int FailedAttempts,
    DateTimeOffset LockedOutAtUtc
) : DomainEvent;

public sealed record UserUnlockedDomainEvent(
    UserId UserId,
    DateTimeOffset UnlockedAtUtc
) : DomainEvent;

public sealed record UserDeactivatedDomainEvent(
    UserId UserId,
    string Reason
) : DomainEvent;
