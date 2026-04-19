using FluentAssertions;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;
using Xunit;

namespace ProvisioningCopilot.Domain.Tests;

public class ProvisioningRequestTests
{
    private static ProvisioningRequest MakePoc()
    {
        var project = ProjectName.Create("invoice-svc").Value;
        return ProvisioningRequest.Create(project, EnvironmentType.Poc, TemplateType.FunctionAppStorageKv,
            "jane@company.com", "westeurope", DateTimeOffset.UtcNow, new[] { "User.Read" }).Value;
    }

    [Fact]
    public void New_poc_has_30_day_expiry()
    {
        var req = MakePoc();
        req.ExpiresAt.Should().NotBeNull();
        (req.ExpiresAt!.Value - req.CreatedAt).TotalDays.Should().BeApproximately(30, 0.01);
    }

    [Fact]
    public void Cost_within_budget_moves_to_pending_approval()
    {
        var req = MakePoc();
        var cost = CostEstimate.Create(15m, 10m, 25m).Value;
        var result = req.SetCostEstimate(cost, 200m);
        result.IsSuccess.Should().BeTrue();
        req.Status.Should().Be(RequestStatus.PendingApproval);
    }

    [Fact]
    public void Cost_above_budget_fails()
    {
        var req = MakePoc();
        var cost = CostEstimate.Create(500m, 400m, 600m).Value;
        var result = req.SetCostEstimate(cost, 200m);
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Tier1_auto_approve_transitions_to_approved()
    {
        var req = MakePoc();
        req.SetCostEstimate(CostEstimate.Create(15m, 10m, 25m).Value, 200m);
        req.ClassifyTier(ApprovalTier.Tier1AutoApprove, RiskLevel.Low);

        var result = req.AutoApprove(DateTimeOffset.UtcNow);
        result.IsSuccess.Should().BeTrue();
        req.Status.Should().Be(RequestStatus.Approved);
        req.ApprovedBy.Should().Be("SYSTEM_AUTO_APPROVE");
    }

    [Fact]
    public void Extension_limit_enforced()
    {
        var req = MakePoc();
        req.SetCostEstimate(CostEstimate.Create(15m, 10m, 25m).Value, 200m);
        req.ClassifyTier(ApprovalTier.Tier1AutoApprove, RiskLevel.Low);
        req.AutoApprove(DateTimeOffset.UtcNow);
        req.MarkProvisioning();
        req.MarkCompleted(DateTimeOffset.UtcNow);

        req.ExtendPoc(30, maxExtensions: 2).IsSuccess.Should().BeTrue();
        req.ExtendPoc(30, maxExtensions: 2).IsSuccess.Should().BeTrue();
        req.ExtendPoc(30, maxExtensions: 2).IsFailure.Should().BeTrue();
    }
}
