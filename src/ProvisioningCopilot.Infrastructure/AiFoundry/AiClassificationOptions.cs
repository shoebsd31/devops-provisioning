namespace ProvisioningCopilot.Infrastructure.AiFoundry;

public sealed class AiClassificationOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ModelDeploymentName { get; set; } = "gpt-4o";
    public string ApiVersion { get; set; } = "2024-12-01-preview";
    public double MinimumConfidence { get; set; } = 0.7;
}
