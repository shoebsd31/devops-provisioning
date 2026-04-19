namespace ProvisioningCopilot.Domain.Enums;

public enum EnvironmentType
{
    Poc,
    Dev,
    Qa,
    Uat,
    Prod
}

public enum RequestStatus
{
    Draft,
    PendingApproval,
    Approved,
    Rejected,
    Provisioning,
    Completed,
    Failed,
    Expired,
    CleanedUp
}

public enum ApprovalTier
{
    Tier1AutoApprove,
    Tier2SingleApproval,
    Tier3MultiApproval
}

public enum RiskLevel
{
    Low,
    Medium,
    High,
    Critical
}

public enum TemplateType
{
    FunctionAppStorageKv,
    ApiAngularSqlStorageKv,
    ApiAngularDataverseSharepoint,
    ApiAngularAiStack,
    ApiAngularContentUnderstanding
}

public enum GraphPermissionType
{
    Delegated,
    Application
}

public enum ApproverGroup
{
    Infra,
    Security
}
