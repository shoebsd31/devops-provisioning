namespace ProvisioningCopilot.Infrastructure.EntraId;

public sealed class EntraIdOptions
{
    public string TenantId { get; set; } = string.Empty;
    public string CompanyPrefix { get; set; } = "ctn";
    public string KeyVaultUri { get; set; } = string.Empty;
    public string CertificateSecretPrefix { get; set; } = "appreg-cert-";
}
