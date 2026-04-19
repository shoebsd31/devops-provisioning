using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;

namespace ProvisioningCopilot.Domain.Interfaces;

public interface IProvisioningRequestRepository
{
    Task<ProvisioningRequest?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ProvisioningRequest>> GetByUserAsync(string upn, CancellationToken ct);
    Task<IReadOnlyList<ProvisioningRequest>> GetExpiringAsync(DateTimeOffset before, CancellationToken ct);
    Task AddAsync(ProvisioningRequest request, CancellationToken ct);
    Task UpdateAsync(ProvisioningRequest request, CancellationToken ct);
}

public interface ITierClassifier
{
    (ApprovalTier tier, RiskLevel risk) Classify(ProvisioningRequest request);
}

public interface IBudgetPolicy
{
    decimal GetMonthlyCeiling(EnvironmentType environment);
}

public interface IPermissionAllowList
{
    bool IsAutoConsentable(string permission, GraphPermissionType type);
    bool IsAllowed(string permission, GraphPermissionType type);
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IAuditLogger
{
    Task LogAsync(Guid? requestId, string action, string performedBy, object? details, CancellationToken ct);
}
