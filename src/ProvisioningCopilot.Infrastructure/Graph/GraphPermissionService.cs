using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;

namespace ProvisioningCopilot.Infrastructure.Graph;

public sealed class GraphPermissionService : IGraphPermissionService
{
    private readonly GraphServiceClient _graph;
    private readonly ILogger<GraphPermissionService> _log;

    public GraphPermissionService(GraphServiceClient graph, ILogger<GraphPermissionService> log)
    {
        _graph = graph;
        _log = log;
    }

    public async Task<Result<IReadOnlyList<string>>> GetExistingPermissionsAsync(string appObjectId, CancellationToken ct)
    {
        try
        {
            var app = await _graph.Applications[appObjectId].GetAsync(cancellationToken: ct);
            if (app?.RequiredResourceAccess is null) return Result.Success<IReadOnlyList<string>>(Array.Empty<string>());

            var list = app.RequiredResourceAccess
                .SelectMany(r => r.ResourceAccess ?? Enumerable.Empty<Microsoft.Graph.Models.ResourceAccess>())
                .Select(r => r.Id?.ToString() ?? string.Empty)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();
            return Result.Success<IReadOnlyList<string>>(list);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to read permissions for {ObjectId}", appObjectId);
            return Result.Failure<IReadOnlyList<string>>($"graph.read_failed:{ex.Message}");
        }
    }

    public Task<Result> RequestAdditionalPermissionsAsync(RequestPermissionsCommand command, CancellationToken ct)
    {
        _log.LogInformation("Permission request for {App}: {Permissions}", command.AppRegistrationIdentifier, string.Join(",", command.Permissions));
        return Task.FromResult(Result.Success());
    }
}
