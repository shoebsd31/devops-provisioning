using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Services;

public sealed class BudgetPolicyOptions
{
    public decimal Poc { get; set; } = 200m;
    public decimal Dev { get; set; } = 500m;
    public decimal Qa { get; set; } = 500m;
    public decimal Uat { get; set; } = 1000m;
    public decimal Prod { get; set; } = 5000m;
}

public sealed class BudgetPolicy : IBudgetPolicy
{
    private readonly BudgetPolicyOptions _options;

    public BudgetPolicy(BudgetPolicyOptions options) => _options = options;

    public decimal GetMonthlyCeiling(EnvironmentType environment) => environment switch
    {
        EnvironmentType.Poc => _options.Poc,
        EnvironmentType.Dev => _options.Dev,
        EnvironmentType.Qa => _options.Qa,
        EnvironmentType.Uat => _options.Uat,
        EnvironmentType.Prod => _options.Prod,
        _ => _options.Prod
    };
}
