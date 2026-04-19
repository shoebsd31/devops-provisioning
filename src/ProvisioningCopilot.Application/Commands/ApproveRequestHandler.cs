using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Commands;

public sealed class ApproveRequestHandler
{
    private readonly IProvisioningRequestRepository _repo;
    private readonly IAuditLogger _audit;
    private readonly IClock _clock;
    private readonly TriggerProvisioningHandler _trigger;
    private readonly IServiceNowService _serviceNow;

    public ApproveRequestHandler(IProvisioningRequestRepository repo, IAuditLogger audit, IClock clock, TriggerProvisioningHandler trigger, IServiceNowService serviceNow)
    {
        _repo = repo;
        _audit = audit;
        _clock = clock;
        _trigger = trigger;
        _serviceNow = serviceNow;
    }

    public async Task<Result> HandleAsync(ApproveCommand cmd, CancellationToken ct)
    {
        var request = await _repo.GetAsync(cmd.RequestId, ct);
        if (request is null) return Result.Failure("request.not_found");

        var approve = request.Approve(cmd.ApproverUpn, _clock.UtcNow);
        if (approve.IsFailure) return approve;

        await _repo.UpdateAsync(request, ct);
        await _audit.LogAsync(request.Id, "Approved", cmd.ApproverUpn, new { group = cmd.Group.ToString() }, ct);
        await _trigger.HandleAsync(new TriggerProvisioningCommand(request.Id), ct);
        return Result.Success();
    }
}
