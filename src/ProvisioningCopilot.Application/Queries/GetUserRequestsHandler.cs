using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Queries;

public sealed class GetUserRequestsHandler
{
    private readonly IProvisioningRequestRepository _repo;

    public GetUserRequestsHandler(IProvisioningRequestRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<ProvisioningPlanDto>> HandleAsync(string upn, CancellationToken ct)
    {
        var requests = await _repo.GetByUserAsync(upn, ct);
        return requests.Select(r => new ProvisioningPlanDto(
            r.Id,
            r.Project.Value,
            r.Environment.ToString(),
            TemplateCatalog.ToSlug(r.Template),
            r.Tier.ToString(),
            r.Risk.ToString(),
            r.EstimatedCost?.MonthlyAmount ?? 0m,
            r.EstimatedCost?.LowEstimate ?? 0m,
            r.EstimatedCost?.HighEstimate ?? 0m,
            r.GraphPermissions.ToList(),
            TemplateCatalog.PlannedResources(r.Template),
            r.ExpiresAt,
            r.Status.ToString())).ToList();
    }
}
