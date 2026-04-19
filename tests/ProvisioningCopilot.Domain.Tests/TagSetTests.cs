using FluentAssertions;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;
using Xunit;

namespace ProvisioningCopilot.Domain.Tests;

public class TagSetTests
{
    private static Dictionary<string, string> Base(string env = "poc") => new()
    {
        ["project"] = "invoice-svc",
        ["environment"] = env,
        ["owner"] = "jane@company.com",
        ["costCenter"] = "CC-1234",
        ["createdBy"] = "provisioning-copilot",
        ["createdAt"] = DateTimeOffset.UtcNow.ToString("O"),
        ["requestId"] = Guid.NewGuid().ToString()
    };

    [Fact]
    public void Missing_required_tag_fails()
    {
        var input = Base();
        input.Remove("owner");
        var result = TagSet.Create(input, EnvironmentType.Poc);
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Poc_without_expires_at_fails()
    {
        var result = TagSet.Create(Base(), EnvironmentType.Poc);
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Poc_with_expires_at_within_60_days_succeeds()
    {
        var input = Base();
        input["expiresAt"] = DateTimeOffset.UtcNow.AddDays(30).ToString("O");
        var result = TagSet.Create(input, EnvironmentType.Poc);
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Poc_with_expires_at_beyond_60_days_fails()
    {
        var input = Base();
        input["expiresAt"] = DateTimeOffset.UtcNow.AddDays(90).ToString("O");
        var result = TagSet.Create(input, EnvironmentType.Poc);
        result.IsFailure.Should().BeTrue();
    }
}
