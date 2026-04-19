using FluentAssertions;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.ValueObjects;
using Xunit;

namespace ProvisioningCopilot.Domain.Tests;

public class ResourceNameTests
{
    [Fact]
    public void FunctionApp_uses_standard_hyphenated_pattern()
    {
        var project = ProjectName.Create("invoice-svc").Value;
        var result = ResourceName.Create("ctn", project, EnvironmentType.Poc, "func", "weu", "001");
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("ctn-invoice-svc-poc-func-weu-001");
    }

    [Fact]
    public void Storage_strips_hyphens_and_caps_at_24_chars()
    {
        var project = ProjectName.Create("invoice-svc").Value;
        var result = ResourceName.Create("ctn", project, EnvironmentType.Poc, "st", "weu", "001");
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Length.Should().BeLessOrEqualTo(24);
        result.Value.Value.Should().NotContain("-");
    }

    [Fact]
    public void Invalid_company_prefix_returns_failure()
    {
        var project = ProjectName.Create("invoice-svc").Value;
        var result = ResourceName.Create("TOOLONGPREFIX", project, EnvironmentType.Poc, "func", "weu", "001");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Invalid_instance_format_returns_failure()
    {
        var project = ProjectName.Create("invoice-svc").Value;
        var result = ResourceName.Create("ctn", project, EnvironmentType.Poc, "func", "weu", "1");
        result.IsFailure.Should().BeTrue();
    }
}
