namespace ProvisioningCopilot.McpServer.Configuration;

public sealed class McpServerOptions
{
    public string PublicBaseUrl { get; set; } = string.Empty;
    public string CallbackSignatureSecret { get; set; } = string.Empty;
}

public sealed class ProvisioningOptions
{
    public string CompanyPrefix { get; set; } = "ctn";
    public string DefaultRegion { get; set; } = "westeurope";
    public string DefaultSubscriptionId { get; set; } = string.Empty;
    public string BicepRegistryUrl { get; set; } = string.Empty;
    public int PocMaxDays { get; set; } = 30;
    public int PocMaxExtensions { get; set; } = 2;
    public string CallbackBaseUrl { get; set; } = string.Empty;
}
