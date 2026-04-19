using System.Text.RegularExpressions;
using CSharpFunctionalExtensions;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Errors;

namespace ProvisioningCopilot.Domain.ValueObjects;

public sealed partial class ResourceName : ValueObject
{
    private static readonly Regex CompanyPrefixPattern = CompanyPrefixRegex();
    private static readonly Regex InstancePattern = InstanceRegex();

    public string Value { get; }
    public string ResourceTypeAbbreviation { get; }

    private ResourceName(string value, string resourceTypeAbbreviation)
    {
        Value = value;
        ResourceTypeAbbreviation = resourceTypeAbbreviation;
    }

    public static Result<ResourceName> Create(
        string companyPrefix,
        ProjectName projectName,
        EnvironmentType environment,
        string resourceTypeAbbreviation,
        string regionAbbreviation,
        string instance)
    {
        if (!CompanyPrefixPattern.IsMatch(companyPrefix))
        {
            return Result.Failure<ResourceName>(DomainErrors.Naming.InvalidCompanyPrefix);
        }

        if (!InstancePattern.IsMatch(instance))
        {
            return Result.Failure<ResourceName>(DomainErrors.Naming.InvalidInstance);
        }

        var env = environment.ToString().ToLowerInvariant();
        var rt = resourceTypeAbbreviation.ToLowerInvariant();
        var region = regionAbbreviation.ToLowerInvariant();

        var isStorage = rt == "st";
        var name = isStorage
            ? BuildStorageAccountName(companyPrefix, projectName.Value, env, region, instance)
            : $"{companyPrefix}-{projectName.Value}-{env}-{rt}-{region}-{instance}";

        var maxLength = rt switch
        {
            "st" => 24,
            "kv" => 24,
            "sql" => 63,
            _ => 90
        };

        if (name.Length > maxLength)
        {
            return Result.Failure<ResourceName>(DomainErrors.Naming.NameTooLong);
        }

        return new ResourceName(name, rt);
    }

    private static string BuildStorageAccountName(string company, string project, string env, string region, string instance)
    {
        var raw = $"{company}{project}{env}st{region}{instance}".Replace("-", string.Empty).ToLowerInvariant();
        return raw.Length > 24 ? raw[..24] : raw;
    }

    public override string ToString() => Value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex("^[a-z]{2,5}$")]
    private static partial Regex CompanyPrefixRegex();

    [GeneratedRegex("^[0-9]{3}$")]
    private static partial Regex InstanceRegex();
}
