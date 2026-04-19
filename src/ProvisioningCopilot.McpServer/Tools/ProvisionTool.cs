using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using ProvisioningCopilot.Application.Commands;
using ProvisioningCopilot.Application.DTOs;

namespace ProvisioningCopilot.McpServer.Tools;

[McpServerToolType]
public sealed class ProvisionTool
{
    private readonly CreateProvisioningRequestHandler _handler;
    private readonly IHttpContextAccessor _httpContext;

    public ProvisionTool(CreateProvisioningRequestHandler handler, IHttpContextAccessor httpContext)
    {
        _handler = handler;
        _httpContext = httpContext;
    }

    [McpServerTool, Description("Request a new Azure environment for your project. Describe what you need in natural language, or specify the template and environment type directly.")]
    public async Task<ProvisioningPlanDto> ProvisionEnvironment(
        [Description("Natural language description OR structured request.")] string description,
        [Description("Override auto-detected project name.")] string? projectName = null,
        [Description("Environment type: poc, dev, qa, uat, or prod. Defaults to poc.")] string? environmentType = null,
        [Description("Azure region. Defaults to westeurope.")] string? region = null,
        CancellationToken ct = default)
    {
        var upn = GetUpn();
        var cmd = new CreateProvisioningRequestCommand(description, projectName, environmentType, region, upn);
        var result = await _handler.HandleAsync(cmd, ct);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error);
        }

        return result.Value;
    }

    private string GetUpn()
    {
        var user = _httpContext.HttpContext?.User;
        return user?.FindFirstValue(ClaimTypes.Upn)
            ?? user?.FindFirstValue("preferred_username")
            ?? user?.FindFirstValue(ClaimTypes.Email)
            ?? throw new UnauthorizedAccessException("Missing UPN claim.");
    }
}
