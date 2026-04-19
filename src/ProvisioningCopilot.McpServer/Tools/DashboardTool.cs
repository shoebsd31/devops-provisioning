using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using ProvisioningCopilot.Application.Queries;

namespace ProvisioningCopilot.McpServer.Tools;

[McpServerToolType]
public sealed class DashboardTool
{
    private readonly GetUserRequestsHandler _handler;
    private readonly IHttpContextAccessor _httpContext;

    public DashboardTool(GetUserRequestsHandler handler, IHttpContextAccessor httpContext)
    {
        _handler = handler;
        _httpContext = httpContext;
    }

    [McpServerTool, Description("View all your provisioned projects, costs, and expiry dates.")]
    public async Task<object> MyProjects(CancellationToken ct = default)
    {
        var upn = _httpContext.HttpContext?.User.FindFirstValue(ClaimTypes.Upn)
            ?? _httpContext.HttpContext?.User.FindFirstValue("preferred_username")
            ?? throw new UnauthorizedAccessException("Missing UPN claim.");

        var requests = await _handler.HandleAsync(upn, ct);
        return new
        {
            upn,
            count = requests.Count,
            monthlyCostTotal = requests.Sum(r => r.EstimatedMonthlyCostEur),
            projects = requests
        };
    }
}
