using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;

namespace ProvisioningCopilot.Application.Interfaces;

public interface IProvisioningOrchestrator
{
    Task<Result<ProvisioningPlanDto>> HandleAsync(CreateProvisioningRequestCommand command, CancellationToken ct);
}

public interface IAiClassificationService
{
    Task<Result<ClassificationResult>> ClassifyAsync(string description, CancellationToken ct);
}

public interface ICostEstimationService
{
    Task<Result<CostEstimate>> EstimateAsync(TemplateType template, EnvironmentType environment, string region, CancellationToken ct);
}

public interface IAzureDevOpsPipelineService
{
    Task<Result<PipelineRun>> TriggerAsync(ProvisioningRequest request, CancellationToken ct);
}

public sealed record PipelineRun(int RunId, string Url);

public interface IServiceNowService
{
    Task<Result<string>> CreateTicketAsync(ProvisioningRequest request, CancellationToken ct);
    Task<Result> UpdateTicketAsync(string ticketId, string status, string? workNote, CancellationToken ct);
}

public interface ITeamsNotificationService
{
    Task<Result> SendApprovalCardAsync(ProvisioningRequest request, ApproverGroup group, CancellationToken ct);
    Task<Result> SendCompletionMessageAsync(ProvisioningRequest request, string keyVaultUri, IReadOnlyList<string> resources, CancellationToken ct);
    Task<Result> SendExpiryReminderAsync(ProvisioningRequest request, int daysUntilExpiry, CancellationToken ct);
}

public interface IEntraIdService
{
    Task<Result<AppRegistrationInfo>> CreateAppRegistrationAsync(ProvisioningRequest request, CancellationToken ct);
    Task<Result> GrantPermissionsAsync(string appObjectId, IReadOnlyList<string> permissions, CancellationToken ct);
    Task<Result> DeleteAppRegistrationAsync(string appObjectId, CancellationToken ct);
}

public sealed record AppRegistrationInfo(string AppId, string ObjectId, string ServicePrincipalId, string DisplayName, string CertificateKeyVaultSecretName);

public interface IGraphPermissionService
{
    Task<Result<IReadOnlyList<string>>> GetExistingPermissionsAsync(string appObjectId, CancellationToken ct);
    Task<Result> RequestAdditionalPermissionsAsync(RequestPermissionsCommand command, CancellationToken ct);
}
