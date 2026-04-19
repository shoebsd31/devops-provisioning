using System.Text.RegularExpressions;
using CSharpFunctionalExtensions;
using ProvisioningCopilot.Domain.Errors;

namespace ProvisioningCopilot.Domain.ValueObjects;

public sealed partial class ProjectName : ValueObject
{
    private static readonly Regex Pattern = ProjectNameRegex();

    public string Value { get; }

    private ProjectName(string value) => Value = value;

    public static Result<ProjectName> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Failure<ProjectName>(DomainErrors.Naming.InvalidProjectName);
        }

        var normalised = raw.Trim().ToLowerInvariant();
        if (normalised.Length < 3 || normalised.Length > 20 || !Pattern.IsMatch(normalised))
        {
            return Result.Failure<ProjectName>(DomainErrors.Naming.InvalidProjectName);
        }

        return new ProjectName(normalised);
    }

    public override string ToString() => Value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex("^[a-z][a-z0-9-]{1,18}[a-z0-9]$")]
    private static partial Regex ProjectNameRegex();
}
