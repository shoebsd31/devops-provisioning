namespace ProvisioningCopilot.Infrastructure.AzureDevOps;

public sealed class AzureDevOpsOptions
{
    public string OrganizationUrl { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public int PipelineId { get; set; }
    public string PatSecretName { get; set; } = "azure-devops-pat";
    public string? Pat { get; set; }
}
