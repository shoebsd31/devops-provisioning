using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.ExpiryFunction;

public sealed class ExpiryFunction
{
    private readonly IProvisioningRequestRepository _repo;
    private readonly ITeamsNotificationService _teams;
    private readonly IServiceNowService _serviceNow;
    private readonly IEntraIdService _entra;
    private readonly IClock _clock;
    private readonly ILogger<ExpiryFunction> _log;

    public ExpiryFunction(
        IProvisioningRequestRepository repo,
        ITeamsNotificationService teams,
        IServiceNowService serviceNow,
        IEntraIdService entra,
        IClock clock,
        ILogger<ExpiryFunction> log)
    {
        _repo = repo;
        _teams = teams;
        _serviceNow = serviceNow;
        _entra = entra;
        _clock = clock;
        _log = log;
    }

    [Function("ProcessExpiringPocs")]
    public async Task Run([TimerTrigger("0 0 6 * * *")] TimerInfo timer, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var horizon = now.AddDays(7);
        var requests = await _repo.GetExpiringAsync(horizon.AddDays(7), ct);

        foreach (var r in requests)
        {
            if (r.Environment != EnvironmentType.Poc || r.ExpiresAt is null) continue;

            var daysUntil = (int)(r.ExpiresAt.Value - now).TotalDays;
            if (daysUntil is 7 or 1)
            {
                await _teams.SendExpiryReminderAsync(r, daysUntil, ct);
                continue;
            }

            if (daysUntil <= 0 && r.Status == RequestStatus.Completed)
            {
                await DeallocateAsync(r, ct);
                continue;
            }

            if (daysUntil <= -7 && r.Status == RequestStatus.Expired)
            {
                await CleanUpAsync(r, ct);
            }
        }

        _log.LogInformation("Processed {Count} candidate requests at {Now}", requests.Count, now);
    }

    private async Task DeallocateAsync(ProvisioningRequest r, CancellationToken ct)
    {
        _log.LogInformation("Deallocating resources for request {RequestId}", r.Id);
        r.MarkExpired();
        await _repo.UpdateAsync(r, ct);
    }

    private async Task CleanUpAsync(ProvisioningRequest r, CancellationToken ct)
    {
        _log.LogInformation("Cleaning up resources for request {RequestId}", r.Id);
        r.MarkCleanedUp();
        await _repo.UpdateAsync(r, ct);
    }
}
