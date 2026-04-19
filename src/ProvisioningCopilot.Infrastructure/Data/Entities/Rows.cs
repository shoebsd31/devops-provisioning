namespace ProvisioningCopilot.Infrastructure.Data.Entities;

public sealed class ProvisioningRequestRow
{
    public Guid Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string EnvironmentType { get; set; } = string.Empty;
    public string TemplateType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ApprovalTier { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = string.Empty;
    public decimal? EstimatedMonthlyCostEur { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? ServiceNowTicketId { get; set; }
    public int? PipelineRunId { get; set; }
    public string? PipelineRunUrl { get; set; }
    public string? ResourceGroupName { get; set; }
    public string Region { get; set; } = "westeurope";
    public int ExtensionCount { get; set; }
    public string GraphPermissionsCsv { get; set; } = string.Empty;
}

public sealed class RequestGraphPermissionRow
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public string PermissionName { get; set; } = string.Empty;
    public string PermissionType { get; set; } = string.Empty;
    public bool ConsentGranted { get; set; }
}

public sealed class ProvisionedResourceRow
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string? AzureResourceId { get; set; }
}

public sealed class AppRegistrationRow
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string ObjectId { get; set; } = string.Empty;
    public string ServicePrincipalId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? CertificateKeyVaultSecretName { get; set; }
}

public sealed class AuditLogRow
{
    public long Id { get; set; }
    public Guid? RequestId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ApprovalRow
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public string ApproverUpn { get; set; } = string.Empty;
    public string ApproverGroup { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
}
