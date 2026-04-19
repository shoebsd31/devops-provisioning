using CSharpFunctionalExtensions;

namespace ProvisioningCopilot.Domain.ValueObjects;

public sealed class CostEstimate : ValueObject
{
    public decimal MonthlyAmount { get; }
    public string Currency { get; }
    public decimal LowEstimate { get; }
    public decimal HighEstimate { get; }

    private CostEstimate(decimal monthly, string currency, decimal low, decimal high)
    {
        MonthlyAmount = monthly;
        Currency = currency;
        LowEstimate = low;
        HighEstimate = high;
    }

    public static Result<CostEstimate> Create(decimal monthlyAmount, decimal low, decimal high, string currency = "EUR")
    {
        if (monthlyAmount < 0 || low < 0 || high < low)
        {
            return Result.Failure<CostEstimate>("cost.invalid_values");
        }

        return new CostEstimate(monthlyAmount, currency, low, high);
    }

    public bool IsWithinBudget(decimal monthlyCeiling) => MonthlyAmount <= monthlyCeiling;

    public override string ToString() => $"{MonthlyAmount:0.00} {Currency}/mo (range {LowEstimate:0}-{HighEstimate:0})";

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return MonthlyAmount;
        yield return Currency;
        yield return LowEstimate;
        yield return HighEstimate;
    }
}
