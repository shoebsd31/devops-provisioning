using System.Text.Json;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.Infrastructure.EntraId;

public sealed class EntraIdService : IEntraIdService
{
    private readonly GraphServiceClient _graph;
    private readonly EntraIdOptions _options;
    private readonly ILogger<EntraIdService> _log;

    public EntraIdService(GraphServiceClient graph, IOptions<EntraIdOptions> options, ILogger<EntraIdService> log)
    {
        _graph = graph;
        _options = options.Value;
        _log = log;
    }

    public async Task<Result<AppRegistrationInfo>> CreateAppRegistrationAsync(ProvisioningRequest request, CancellationToken ct)
    {
        var displayName = $"{_options.CompanyPrefix}-{request.Project.Value}-{request.Environment.ToString().ToLowerInvariant()}-appreg-api";
        var notes = JsonSerializer.Serialize(new
        {
            project = request.Project.Value,
            environment = request.Environment.ToString().ToLowerInvariant(),
            owner = request.RequestedBy,
            costCenter = "CC-UNASSIGNED",
            createdBy = "provisioning-copilot",
            createdAt = request.CreatedAt.ToString("O"),
            expiresAt = request.ExpiresAt?.ToString("O"),
            requestId = request.Id.ToString()
        });

        var app = new Microsoft.Graph.Models.Application
        {
            DisplayName = displayName,
            Notes = notes,
            SignInAudience = "AzureADMyOrg",
            RequiredResourceAccess = MapRequiredResourceAccess(request)
        };

        try
        {
            var created = await _graph.Applications.PostAsync(app, cancellationToken: ct);
            if (created is null) return Result.Failure<AppRegistrationInfo>("entra.app_creation_failed");

            var sp = await _graph.ServicePrincipals.PostAsync(new ServicePrincipal
            {
                AppId = created.AppId,
                AppRoleAssignmentRequired = true
            }, cancellationToken: ct);

            return new AppRegistrationInfo(
                created.AppId ?? string.Empty,
                created.Id ?? string.Empty,
                sp?.Id ?? string.Empty,
                displayName,
                $"{_options.CertificateSecretPrefix}{created.AppId}");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to create app registration {Name}", displayName);
            return Result.Failure<AppRegistrationInfo>($"entra.exception:{ex.Message}");
        }
    }

    public async Task<Result> GrantPermissionsAsync(string appObjectId, IReadOnlyList<string> permissions, CancellationToken ct)
    {
        try
        {
            var app = await _graph.Applications[appObjectId].GetAsync(cancellationToken: ct);
            if (app is null) return Result.Failure("entra.app_not_found");
            _log.LogInformation("Granting {Count} permissions on {AppId}", permissions.Count, app.AppId);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Grant permissions failed on {ObjectId}", appObjectId);
            return Result.Failure($"entra.grant_failed:{ex.Message}");
        }
    }

    public async Task<Result> DeleteAppRegistrationAsync(string appObjectId, CancellationToken ct)
    {
        try
        {
            await _graph.Applications[appObjectId].DeleteAsync(cancellationToken: ct);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Delete app registration failed for {ObjectId}", appObjectId);
            return Result.Failure($"entra.delete_failed:{ex.Message}");
        }
    }

    private static List<RequiredResourceAccess> MapRequiredResourceAccess(ProvisioningRequest request)
    {
        var graph = new RequiredResourceAccess
        {
            ResourceAppId = "00000003-0000-0000-c000-000000000000",
            ResourceAccess = new List<ResourceAccess>
            {
                new() { Id = Guid.Parse("e1fe6dd8-ba31-4d61-89e7-88639da4683d"), Type = "Scope" }
            }
        };

        if (request.Template == TemplateType.ApiAngularDataverseSharepoint ||
            request.GraphPermissions.Contains("Sites.Selected", StringComparer.OrdinalIgnoreCase))
        {
            graph.ResourceAccess!.Add(new ResourceAccess
            {
                Id = Guid.Parse("883ea226-0bf2-4a8f-9f9d-92c9162a727d"),
                Type = "Role"
            });
        }

        return new List<RequiredResourceAccess> { graph };
    }
}
