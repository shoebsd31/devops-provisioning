using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using ProvisioningCopilot.Application.Commands;
using ProvisioningCopilot.Application.DTOs;

namespace ProvisioningCopilot.McpServer.Tools;

[McpServerToolType]
public sealed class PermissionTool
{
    private readonly RequestPermissionsHandler _handler;
    private readonly IHttpContextAccessor _httpContext;

    public PermissionTool(RequestPermissionsHandler handler, IHttpContextAccessor httpContext)
    {
        _handler = handler;
        _httpContext = httpContext;
    }

    [McpServerTool, Description("Request additional Graph API permissions for an existing app registration.")]
    public async Task<string> RequestPermissions(
        [Description("Name or object ID of the app registration.")] string appRegistrationName,
        [Description("List of Graph permission names (e.g. User.Read, Sites.Selected).")] string[] permissions,
        [Description("Why these permissions are needed.")] string justification,
        CancellationToken ct = default)
    {
        var upn = _httpContext.HttpContext?.User.FindFirstValue(ClaimTypes.Upn)
            ?? _httpContext.HttpContext?.User.FindFirstValue("preferred_username")
            ?? throw new UnauthorizedAccessException("Missing UPN claim.");

        var cmd = new RequestPermissionsCommand(appRegistrationName, permissions, justification, upn);
        var result = await _handler.HandleAsync(cmd, ct);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error);
        }

        return "Permission request submitted. Elevated permissions will be routed for Tier 3 approval.";
    }
}
