using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Services;

public sealed class TierClassifier : ITierClassifier
{
    private static readonly HashSet<string> ElevatedPermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Sites.Read.All",
        "Sites.ReadWrite.All",
        "Mail.Send",
        "Directory.ReadWrite.All",
        "Application.ReadWrite.All"
    };

    public (ApprovalTier tier, RiskLevel risk) Classify(ProvisioningRequest request)
    {
        var envScore = request.Environment switch
        {
            EnvironmentType.Poc => 0,
            EnvironmentType.Dev or EnvironmentType.Qa => 1,
            EnvironmentType.Uat => 2,
            EnvironmentType.Prod => 3,
            _ => 0
        };

        var hasCritical = request.GraphPermissions.Any(p => p.Equals("Directory.ReadWrite.All", StringComparison.OrdinalIgnoreCase));
        var hasElevated = request.GraphPermissions.Any(p => ElevatedPermissions.Contains(p));

        var permScore = hasCritical ? 3 : hasElevated ? 2 : request.GraphPermissions.Any(p => p.Equals("Sites.Selected", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;

        var cost = request.EstimatedCost?.MonthlyAmount ?? 0m;
        var costScore = cost switch { < 50 => 0, < 200 => 1, < 1000 => 2, _ => 3 };

        var total = envScore + permScore + costScore;

        var tier = total switch
        {
            <= 1 => ApprovalTier.Tier1AutoApprove,
            <= 3 => ApprovalTier.Tier2SingleApproval,
            _ => ApprovalTier.Tier3MultiApproval
        };

        if (request.Environment == EnvironmentType.Prod || hasElevated || hasCritical)
        {
            tier = ApprovalTier.Tier3MultiApproval;
        }

        var risk = Math.Max(envScore, Math.Max(permScore, costScore)) switch
        {
            3 => RiskLevel.Critical,
            2 => RiskLevel.High,
            1 => RiskLevel.Medium,
            _ => RiskLevel.Low
        };

        return (tier, risk);
    }
}
