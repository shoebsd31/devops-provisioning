using FluentAssertions;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Enums;
using Xunit;

namespace ProvisioningCopilot.Application.Tests;

public class PermissionAllowListTests
{
    private readonly PermissionAllowList _list = new();

    [Fact]
    public void UserRead_is_auto_consentable()
    {
        _list.IsAutoConsentable("User.Read", GraphPermissionType.Delegated).Should().BeTrue();
    }

    [Fact]
    public void SitesReadAll_requires_tier3()
    {
        _list.IsAutoConsentable("Sites.Read.All", GraphPermissionType.Application).Should().BeFalse();
        _list.IsAllowed("Sites.Read.All", GraphPermissionType.Application).Should().BeTrue();
    }

    [Fact]
    public void Unknown_permission_is_rejected()
    {
        _list.IsAllowed("NonExistent.Perm", GraphPermissionType.Application).Should().BeFalse();
    }
}
