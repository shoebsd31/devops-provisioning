namespace ProvisioningCopilot.Infrastructure.Teams;

public sealed class TeamsOptions
{
    public string WebhookUrl { get; set; } = string.Empty;
    public string InfraApproversChannelId { get; set; } = string.Empty;
    public string SecurityApproversChannelId { get; set; } = string.Empty;
}
