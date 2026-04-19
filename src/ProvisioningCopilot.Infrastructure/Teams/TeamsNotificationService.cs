using System.Net.Http.Json;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.Infrastructure.Teams;

public sealed class TeamsNotificationService : ITeamsNotificationService
{
    private readonly HttpClient _http;
    private readonly TeamsOptions _options;
    private readonly ILogger<TeamsNotificationService> _log;

    public TeamsNotificationService(HttpClient http, IOptions<TeamsOptions> options, ILogger<TeamsNotificationService> log)
    {
        _http = http;
        _options = options.Value;
        _log = log;
    }

    public async Task<Result> SendApprovalCardAsync(ProvisioningRequest request, ApproverGroup group, CancellationToken ct)
    {
        var card = AdaptiveCardFactory.CreateApprovalCard(request);
        var envelope = new
        {
            type = "message",
            attachments = new[]
            {
                new { contentType = "application/vnd.microsoft.card.adaptive", content = card }
            },
            channelId = group == ApproverGroup.Security ? _options.SecurityApproversChannelId : _options.InfraApproversChannelId
        };

        return await PostAsync(envelope, ct);
    }

    public async Task<Result> SendCompletionMessageAsync(ProvisioningRequest request, string keyVaultUri, IReadOnlyList<string> resources, CancellationToken ct)
    {
        var text = $"Your {request.Environment} environment '{request.Project.Value}' is ready.\n" +
                   $"Key Vault: {keyVaultUri}\nResources: {string.Join(", ", resources)}";
        return await PostAsync(new { type = "message", text }, ct);
    }

    public async Task<Result> SendExpiryReminderAsync(ProvisioningRequest request, int daysUntilExpiry, CancellationToken ct)
    {
        var text = $"Your POC '{request.Project.Value}' expires in {daysUntilExpiry} day(s). " +
                   "Reply with 'extend' to add 30 days or 'teardown' to stop resources now.";
        return await PostAsync(new { type = "message", text }, ct);
    }

    private async Task<Result> PostAsync(object payload, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookUrl))
        {
            _log.LogWarning("Teams webhook URL not configured; skipping notification.");
            return Result.Success();
        }

        try
        {
            using var resp = await _http.PostAsJsonAsync(_options.WebhookUrl, payload, ct);
            return resp.IsSuccessStatusCode
                ? Result.Success()
                : Result.Failure($"teams.post_failed:{resp.StatusCode}");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Teams post threw");
            return Result.Failure($"teams.exception:{ex.Message}");
        }
    }
}
