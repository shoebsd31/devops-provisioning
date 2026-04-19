using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.Infrastructure.AiFoundry;

public sealed class AiClassificationService : IAiClassificationService
{
    private const string SystemPrompt = """
You are an Azure infrastructure classification agent. Given a natural language
description of an infrastructure need, output strict JSON only, no markdown, with:
{
  "projectName": "kebab-case (3-20 chars)",
  "environment": "poc|dev|qa|uat|prod",
  "template": "function-app-storage-kv|api-angular-sql-storage-kv|api-angular-dataverse-sharepoint|api-angular-ai-stack|api-angular-content-understanding",
  "graphPermissions": ["User.Read", ...],
  "summary": "one-line summary",
  "confidence": 0.0-1.0,
  "clarificationNeeded": "question if confidence < 0.7"
}
Rules: "POC|proof of concept|experiment|prototype" -> poc.
Function App|serverless|event-driven -> function-app-storage-kv.
API + SQL|database -> api-angular-sql-storage-kv.
SharePoint|Dataverse|Power Platform -> api-angular-dataverse-sharepoint. Include Sites.Selected.
AI|GPT|LLM|document intelligence|AI Search|cognitive -> api-angular-ai-stack.
Content Understanding -> api-angular-content-understanding.
Always include User.Read. Respond ONLY with valid JSON.
""";

    private readonly HttpClient _http;
    private readonly AiClassificationOptions _options;
    private readonly ILogger<AiClassificationService> _log;

    public AiClassificationService(HttpClient http, IOptions<AiClassificationOptions> options, ILogger<AiClassificationService> log)
    {
        _http = http;
        _options = options.Value;
        _log = log;
    }

    public async Task<Result<ClassificationResult>> ClassifyAsync(string description, CancellationToken ct)
    {
        var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{_options.ModelDeploymentName}/chat/completions?api-version={_options.ApiVersion}";
        var body = new
        {
            messages = new object[]
            {
                new { role = "system", content = SystemPrompt },
                new { role = "user", content = description }
            },
            temperature = 0.1,
            response_format = new { type = "json_object" }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        req.Headers.Add("api-key", _options.ApiKey);

        using var resp = await _http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var payload = await resp.Content.ReadAsStringAsync(ct);
            _log.LogError("AI Foundry call failed: {Status} {Body}", resp.StatusCode, payload);
            return Result.Failure<ClassificationResult>("ai.classification_failed");
        }

        var raw = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var content = raw.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content)) return Result.Failure<ClassificationResult>("ai.empty_response");

        return Parse(content!);
    }

    private Result<ClassificationResult> Parse(string content)
    {
        try
        {
            var node = JsonNode.Parse(content)!;
            var env = Enum.Parse<EnvironmentType>(node["environment"]!.GetValue<string>(), ignoreCase: true);
            var template = TemplateFromSlug(node["template"]!.GetValue<string>());
            var permissions = node["graphPermissions"]?.AsArray().Select(x => x!.GetValue<string>()).ToList() ?? new List<string> { "User.Read" };
            var confidence = node["confidence"]?.GetValue<double>() ?? 0.5;
            var result = new ClassificationResult(
                node["projectName"]!.GetValue<string>(),
                env,
                template,
                permissions,
                node["summary"]?.GetValue<string>() ?? string.Empty,
                confidence,
                confidence < _options.MinimumConfidence ? node["clarificationNeeded"]?.GetValue<string>() : null);
            return result;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to parse AI classification response: {Content}", content);
            return Result.Failure<ClassificationResult>("ai.parse_error");
        }
    }

    private static TemplateType TemplateFromSlug(string slug) => slug switch
    {
        "function-app-storage-kv" => TemplateType.FunctionAppStorageKv,
        "api-angular-sql-storage-kv" => TemplateType.ApiAngularSqlStorageKv,
        "api-angular-dataverse-sharepoint" => TemplateType.ApiAngularDataverseSharepoint,
        "api-angular-ai-stack" => TemplateType.ApiAngularAiStack,
        "api-angular-content-understanding" => TemplateType.ApiAngularContentUnderstanding,
        _ => throw new ArgumentOutOfRangeException(nameof(slug), slug, "Unknown template slug")
    };
}
