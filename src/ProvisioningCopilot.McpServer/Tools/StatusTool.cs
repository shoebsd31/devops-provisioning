using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Queries;

namespace ProvisioningCopilot.McpServer.Tools;

[McpServerToolType]
public sealed class StatusTool
{
    private readonly GetRequestStatusHandler _status;
    private readonly GetUserRequestsHandler _userRequests;
    private readonly IHttpContextAccessor _httpContext;

    public StatusTool(GetRequestStatusHandler status, GetUserRequestsHandler userRequests, IHttpContextAccessor httpContext)
    {
        _status = status;
        _userRequests = userRequests;
        _httpContext = httpContext;
    }

    [McpServerTool, Description("Check the status of a provisioning request.")]
    public async Task<object> CheckStatus(
        [Description("Specific request ID to check.")] string? requestId = null,
        [Description("If true, return all requests for the current user.")] bool showAll = false,
        CancellationToken ct = default)
    {
        if (showAll || string.IsNullOrWhiteSpace(requestId))
        {
            var upn = _httpContext.HttpContext?.User.FindFirstValue(ClaimTypes.Upn)
                ?? _httpContext.HttpContext?.User.FindFirstValue("preferred_username")
                ?? throw new UnauthorizedAccessException("Missing UPN claim.");
            return await _userRequests.HandleAsync(upn, ct);
        }

        if (!Guid.TryParse(requestId, out var id))
        {
            throw new ArgumentException("requestId must be a GUID.", nameof(requestId));
        }

        var result = await _status.HandleAsync(id, ct);
        return result.IsFailure
            ? throw new InvalidOperationException(result.Error)
            : (RequestStatusDto)result.Value;
    }
}
