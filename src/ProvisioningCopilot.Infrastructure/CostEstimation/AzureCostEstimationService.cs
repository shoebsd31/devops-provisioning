using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;

namespace ProvisioningCopilot.Infrastructure.CostEstimation;

// Static model based on PRD section 12.2. Can be swapped for Azure Retail Prices API later.
public sealed class AzureCostEstimationService : ICostEstimationService
{
    public Task<Result<CostEstimate>> EstimateAsync(TemplateType template, EnvironmentType environment, string region, CancellationToken ct)
    {
        var (pocLow, pocMid, pocHigh) = TemplateCatalog.PocEstimate(template);
        var multiplier = environment switch
        {
            EnvironmentType.Poc => 1m,
            EnvironmentType.Dev or EnvironmentType.Qa => 6m,
            EnvironmentType.Uat => 12m,
            EnvironmentType.Prod => 25m,
            _ => 1m
        };

        var low = Math.Round(pocLow * multiplier, 2);
        var mid = Math.Round(pocMid * multiplier, 2);
        var high = Math.Round(pocHigh * multiplier, 2);
        return Task.FromResult(CostEstimate.Create(mid, low, high));
    }
}
