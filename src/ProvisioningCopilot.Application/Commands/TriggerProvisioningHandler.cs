using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Commands;

public sealed class TriggerProvisioningHandler
{
    private readonly IProvisioningRequestRepository _repo;
    private readonly IAzureDevOpsPipelineService _pipeline;
    private readonly IEntraIdService _entra;
    private readonly IAuditLogger _audit;
    private readonly ILogger<TriggerProvisioningHandler> _log;

    public TriggerProvisioningHandler(
        IProvisioningRequestRepository repo,
        IAzureDevOpsPipelineService pipeline,
        IEntraIdService entra,
        IAuditLogger audit,
        ILogger<TriggerProvisioningHandler> log)
    {
        _repo = repo;
        _pipeline = pipeline;
        _entra = entra;
        _audit = audit;
        _log = log;
    }

    public async Task<Result> HandleAsync(TriggerProvisioningCommand cmd, CancellationToken ct)
    {
        var request = await _repo.GetAsync(cmd.RequestId, ct);
        if (request is null) return Result.Failure("request.not_found");

        var appReg = await _entra.CreateAppRegistrationAsync(request, ct);
        if (appReg.IsFailure)
        {
            _log.LogError("App registration creation failed: {Error}", appReg.Error);
            return appReg;
        }

        var mark = request.MarkProvisioning();
        if (mark.IsFailure) return mark;

        await _repo.UpdateAsync(request, ct);
        var pipelineResult = await _pipeline.TriggerAsync(request, ct);
        if (pipelineResult.IsFailure)
        {
            request.MarkFailed();
            await _repo.UpdateAsync(request, ct);
            return pipelineResult;
        }

        await _audit.LogAsync(request.Id, "PipelineTriggered", "SYSTEM", new { pipelineRunId = pipelineResult.Value.RunId }, ct);
        return Result.Success();
    }
}
