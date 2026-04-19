using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Entities;

namespace ProvisioningCopilot.Infrastructure.AzureDevOps;

public sealed class AzureDevOpsPipelineService : IAzureDevOpsPipelineService
{
    private readonly HttpClient _http;
    private readonly AzureDevOpsOptions _options;
    private readonly ILogger<AzureDevOpsPipelineService> _log;

    public AzureDevOpsPipelineService(HttpClient http, IOptions<AzureDevOpsOptions> options, ILogger<AzureDevOpsPipelineService> log)
    {
        _http = http;
        _options = options.Value;
        _log = log;
        if (!string.IsNullOrWhiteSpace(_options.Pat))
        {
            var bytes = Encoding.ASCII.GetBytes($":{_options.Pat}");
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes));
        }
    }

    public async Task<Result<PipelineRun>> TriggerAsync(ProvisioningRequest request, CancellationToken ct)
    {
        var url = $"{_options.OrganizationUrl.TrimEnd('/')}/{_options.ProjectName}/_apis/pipelines/{_options.PipelineId}/runs?api-version=7.1";

        var tags = new Dictionary<string, string>
        {
            ["project"] = request.Project.Value,
            ["environment"] = request.Environment.ToString().ToLowerInvariant(),
            ["owner"] = request.RequestedBy,
            ["costCenter"] = "CC-UNASSIGNED",
            ["createdBy"] = "provisioning-copilot",
            ["createdAt"] = request.CreatedAt.ToString("O"),
            ["requestId"] = request.Id.ToString(),
            ["approvedBy"] = request.ApprovedBy ?? "SYSTEM_AUTO_APPROVE"
        };
        if (request.ExpiresAt is { } exp) tags["expiresAt"] = exp.ToString("O");

        var body = new
        {
            templateParameters = new Dictionary<string, string>
            {
                ["templateName"] = TemplateCatalog.ToSlug(request.Template),
                ["projectName"] = request.Project.Value,
                ["environmentType"] = request.Environment.ToString().ToLowerInvariant(),
                ["location"] = request.Region,
                ["companyPrefix"] = "ctn",
                ["ownerObjectId"] = string.Empty,
                ["servicePrincipalObjectId"] = string.Empty,
                ["requestId"] = request.Id.ToString(),
                ["tags"] = JsonSerializer.Serialize(tags)
            }
        };

        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var payload = await resp.Content.ReadAsStringAsync(ct);
            _log.LogError("Azure DevOps pipeline trigger failed: {Status} {Body}", resp.StatusCode, payload);
            return Result.Failure<PipelineRun>("pipeline.trigger_failed");
        }

        var json = await resp.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: ct);
        var runId = json?["id"]?.GetValue<int>() ?? 0;
        var webUrl = json?["_links"]?["web"]?["href"]?.GetValue<string>() ?? string.Empty;
        return new PipelineRun(runId, webUrl);
    }
}
