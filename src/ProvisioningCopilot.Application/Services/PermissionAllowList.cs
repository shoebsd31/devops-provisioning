using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Services;

public sealed class PermissionAllowList : IPermissionAllowList
{
    private static readonly HashSet<(string, GraphPermissionType)> AutoConsent = new()
    {
        ("User.Read", GraphPermissionType.Delegated),
        ("User.ReadBasic.All", GraphPermissionType.Delegated),
        ("openid", GraphPermissionType.Delegated),
        ("profile", GraphPermissionType.Delegated),
        ("email", GraphPermissionType.Delegated),
        ("Sites.Selected", GraphPermissionType.Application)
    };

    private static readonly HashSet<(string, GraphPermissionType)> Tier3Only = new()
    {
        ("Sites.Read.All", GraphPermissionType.Application),
        ("Sites.ReadWrite.All", GraphPermissionType.Application),
        ("Mail.Send", GraphPermissionType.Application),
        ("Directory.ReadWrite.All", GraphPermissionType.Application),
        ("Application.ReadWrite.All", GraphPermissionType.Application)
    };

    public bool IsAutoConsentable(string permission, GraphPermissionType type) =>
        AutoConsent.Contains((permission, type));

    public bool IsAllowed(string permission, GraphPermissionType type) =>
        AutoConsent.Contains((permission, type)) || Tier3Only.Contains((permission, type));
}
