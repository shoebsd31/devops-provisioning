using CSharpFunctionalExtensions;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Errors;

namespace ProvisioningCopilot.Domain.ValueObjects;

public sealed class TagSet : ValueObject
{
    public const int PocMaxDays = 60;

    public static readonly IReadOnlyCollection<string> RequiredKeys = new[]
    {
        "project", "environment", "owner", "costCenter", "createdBy", "createdAt", "requestId"
    };

    public IReadOnlyDictionary<string, string> Values { get; }

    private TagSet(IReadOnlyDictionary<string, string> values) => Values = values;

    public static Result<TagSet> Create(IDictionary<string, string> input, EnvironmentType environment)
    {
        foreach (var key in RequiredKeys)
        {
            if (!input.ContainsKey(key) || string.IsNullOrWhiteSpace(input[key]))
            {
                return Result.Failure<TagSet>($"{DomainErrors.Tags.MissingRequiredTag}:{key}");
            }
        }

        if (environment == EnvironmentType.Poc)
        {
            if (!input.TryGetValue("expiresAt", out var expiresAtRaw) || !DateTimeOffset.TryParse(expiresAtRaw, out var expiresAt))
            {
                return Result.Failure<TagSet>(DomainErrors.Tags.PocMissingExpiry);
            }

            if (!DateTimeOffset.TryParse(input["createdAt"], out var createdAt))
            {
                return Result.Failure<TagSet>($"{DomainErrors.Tags.MissingRequiredTag}:createdAt");
            }

            if (expiresAt > createdAt.AddDays(PocMaxDays))
            {
                return Result.Failure<TagSet>(DomainErrors.Tags.PocExpiryTooFar);
            }
        }

        return new TagSet(new Dictionary<string, string>(input, StringComparer.OrdinalIgnoreCase));
    }

    public override string ToString() =>
        string.Join(";", Values.Select(kv => $"{kv.Key}={kv.Value}"));

    protected override IEnumerable<object> GetEqualityComponents()
    {
        foreach (var (key, value) in Values.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            yield return key;
            yield return value;
        }
    }
}
