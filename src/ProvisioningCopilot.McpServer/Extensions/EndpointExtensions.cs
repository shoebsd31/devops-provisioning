using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ProvisioningCopilot.Application.Commands;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.McpServer.Extensions;

public static class EndpointExtensions
{
    public static IEndpointRouteBuilder MapCallbackEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/approvals/callback", async (
            HttpContext ctx,
            ApprovalCallback body,
            ApproveRequestHandler approve,
            RejectRequestHandler reject,
            CancellationToken ct) =>
        {
            if (body.Action.Equals("approve", StringComparison.OrdinalIgnoreCase))
            {
                var group = body.Group?.Equals("security", StringComparison.OrdinalIgnoreCase) == true
                    ? ApproverGroup.Security : ApproverGroup.Infra;
                var result = await approve.HandleAsync(new ApproveCommand(body.RequestId, body.ApproverUpn, group), ct);
                return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
            }

            var r = await reject.HandleAsync(new RejectCommand(body.RequestId, body.ApproverUpn, body.Reason ?? "no reason"), ct);
            return r.IsSuccess ? Results.Ok() : Results.BadRequest(r.Error);
        }).RequireAuthorization();

        app.MapPost("/api/callbacks/pipeline", async (
            PipelineCallback body,
            CancellationToken ct) => Results.Ok(body)).RequireAuthorization();

        app.MapPost("/api/poc/extend", async (
            ExtendRequest body,
            CancellationToken ct) => Results.Ok(body)).RequireAuthorization();

        return app;
    }
}

public sealed record ApprovalCallback(Guid RequestId, string Action, string ApproverUpn, string? Reason, string? Group);
public sealed record ExtendRequest(Guid RequestId, int Days);
