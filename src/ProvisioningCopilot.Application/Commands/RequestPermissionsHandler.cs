using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Errors;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Commands;

public sealed class RequestPermissionsHandler
{
    private readonly IPermissionAllowList _allowList;
    private readonly IGraphPermissionService _graphService;
    private readonly IAuditLogger _audit;

    public RequestPermissionsHandler(IPermissionAllowList allowList, IGraphPermissionService graphService, IAuditLogger audit)
    {
        _allowList = allowList;
        _graphService = graphService;
        _audit = audit;
    }

    public async Task<Result> HandleAsync(RequestPermissionsCommand cmd, CancellationToken ct)
    {
        foreach (var perm in cmd.Permissions)
        {
            if (!_allowList.IsAllowed(perm, GraphPermissionType.Application) &&
                !_allowList.IsAllowed(perm, GraphPermissionType.Delegated))
            {
                return Result.Failure($"{DomainErrors.Request.PermissionNotAllowed}:{perm}");
            }
        }

        var result = await _graphService.RequestAdditionalPermissionsAsync(cmd, ct);
        if (result.IsFailure) return result;

        await _audit.LogAsync(null, "PermissionsRequested", cmd.RequestedBy,
            new { cmd.AppRegistrationIdentifier, cmd.Permissions, cmd.Justification }, ct);
        return Result.Success();
    }
}
