using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.Application.DTOs;

public sealed record CreateProvisioningRequestCommand(
    string Description,
    string? ProjectName,
    string? EnvironmentType,
    string? Region,
    string RequestedBy
);

public sealed record ProvisioningPlanDto(
    Guid RequestId,
    string ProjectName,
    string Environment,
    string Template,
    string ApprovalTier,
    string RiskLevel,
    decimal EstimatedMonthlyCostEur,
    decimal LowEstimateEur,
    decimal HighEstimateEur,
    IReadOnlyList<string> GraphPermissions,
    IReadOnlyList<string> PlannedResources,
    DateTimeOffset? ExpiresAt,
    string Status
);

public sealed record RequestStatusDto(
    Guid RequestId,
    string Status,
    string? PipelineRunUrl,
    IReadOnlyList<string> ProvisionedResources,
    string? KeyVaultUri,
    DateTimeOffset? ExpiresAt
);

public sealed record ClassificationResult(
    string ProjectName,
    EnvironmentType Environment,
    TemplateType Template,
    IReadOnlyList<string> GraphPermissions,
    string Summary,
    double Confidence,
    string? ClarificationNeeded
);

public sealed record ApproveCommand(Guid RequestId, string ApproverUpn, ApproverGroup Group);
public sealed record RejectCommand(Guid RequestId, string ApproverUpn, string Reason);
public sealed record TriggerProvisioningCommand(Guid RequestId);

public sealed record RequestPermissionsCommand(
    string AppRegistrationIdentifier,
    IReadOnlyList<string> Permissions,
    string Justification,
    string RequestedBy
);

public sealed record PipelineCallback(
    Guid RequestId,
    bool Success,
    string? ErrorMessage,
    IReadOnlyDictionary<string, string> Outputs
);
