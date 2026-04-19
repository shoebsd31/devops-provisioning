using FluentAssertions;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;
using Xunit;

namespace ProvisioningCopilot.Application.Tests;

public class TierClassifierTests
{
    private static ProvisioningRequest MakeRequest(EnvironmentType env, IEnumerable<string>? perms = null, decimal cost = 20m)
    {
        var project = ProjectName.Create("demo-svc").Value;
        var req = ProvisioningRequest.Create(project, env, TemplateType.FunctionAppStorageKv,
            "jane@company.com", "westeurope", DateTimeOffset.UtcNow, perms ?? new[] { "User.Read" }).Value;
        req.SetCostEstimate(CostEstimate.Create(cost, cost, cost).Value, 10_000m);
        return req;
    }

    [Fact]
    public void Poc_with_minimal_permissions_is_tier1()
    {
        var tier = new TierClassifier().Classify(MakeRequest(EnvironmentType.Poc)).tier;
        tier.Should().Be(ApprovalTier.Tier1AutoApprove);
    }

    [Fact]
    public void Prod_always_tier3()
    {
        var tier = new TierClassifier().Classify(MakeRequest(EnvironmentType.Prod, cost: 50m)).tier;
        tier.Should().Be(ApprovalTier.Tier3MultiApproval);
    }

    [Fact]
    public void Elevated_permissions_escalate_to_tier3()
    {
        var tier = new TierClassifier().Classify(MakeRequest(EnvironmentType.Dev, new[] { "Directory.ReadWrite.All" })).tier;
        tier.Should().Be(ApprovalTier.Tier3MultiApproval);
    }
}
