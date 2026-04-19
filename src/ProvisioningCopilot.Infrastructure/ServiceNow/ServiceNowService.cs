using System.Net.Http.Json;
using System.Text.Json.Nodes;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Entities;

namespace ProvisioningCopilot.Infrastructure.ServiceNow;

public sealed class ServiceNowService : IServiceNowService
{
    private readonly HttpClient _http;
    private readonly ServiceNowOptions _options;
    private readonly ILogger<ServiceNowService> _log;

    public ServiceNowService(HttpClient http, IOptions<ServiceNowOptions> options, ILogger<ServiceNowService> log)
    {
        _http = http;
        _options = options.Value;
        _log = log;
    }

    public async Task<Result<string>> CreateTicketAsync(ProvisioningRequest request, CancellationToken ct)
    {
        var body = new
        {
            short_description = $"Azure Provisioning: {request.Project.Value} ({request.Environment.ToString().ToLowerInvariant()})",
            description = $"Template: {TemplateCatalog.ToSlug(request.Template)}\nRisk: {request.Risk}\nEst. Cost: €{request.EstimatedCost?.MonthlyAmount ?? 0}/mo\nGraph Permissions: {string.Join(", ", request.GraphPermissions)}\n\nAuto-created by Provisioning Copilot",
            assignment_group = _options.AssignmentGroup,
            category = "Cloud Infrastructure",
            priority = 4,
            u_request_id = request.Id.ToString(),
            u_approval_tier = request.Tier.ToString(),
            u_environment_type = request.Environment.ToString().ToLowerInvariant()
        };

        var url = $"{_options.InstanceUrl.TrimEnd('/')}/api/now/table/sc_request";
        try
        {
            using var resp = await _http.PostAsJsonAsync(url, body, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var text = await resp.Content.ReadAsStringAsync(ct);
                _log.LogError("ServiceNow create failed: {Status} {Body}", resp.StatusCode, text);
                return Result.Failure<string>("servicenow.create_failed");
            }

            var node = await resp.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: ct);
            var sysId = node?["result"]?["sys_id"]?.GetValue<string>() ?? string.Empty;
            return sysId;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "ServiceNow create threw");
            return Result.Failure<string>($"servicenow.exception:{ex.Message}");
        }
    }

    public async Task<Result> UpdateTicketAsync(string ticketId, string status, string? workNote, CancellationToken ct)
    {
        var body = new { state = status, work_notes = workNote };
        var url = $"{_options.InstanceUrl.TrimEnd('/')}/api/now/table/sc_request/{ticketId}";
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Patch, url) { Content = JsonContent.Create(body) };
            using var resp = await _http.SendAsync(req, ct);
            return resp.IsSuccessStatusCode
                ? Result.Success()
                : Result.Failure($"servicenow.update_failed:{resp.StatusCode}");
        }
        catch (Exception ex)
        {
            return Result.Failure($"servicenow.exception:{ex.Message}");
        }
    }
}
