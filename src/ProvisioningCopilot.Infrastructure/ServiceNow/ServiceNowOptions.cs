namespace ProvisioningCopilot.Infrastructure.ServiceNow;

public sealed class ServiceNowOptions
{
    public string InstanceUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecretName { get; set; } = "servicenow-client-secret";
    public string? ClientSecret { get; set; }
    public string AssignmentGroup { get; set; } = "Infrastructure Team";
}
