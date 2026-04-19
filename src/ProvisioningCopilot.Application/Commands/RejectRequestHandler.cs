using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Commands;

public sealed class RejectRequestHandler
{
    private readonly IProvisioningRequestRepository _repo;
    private readonly IAuditLogger _audit;
    private readonly IClock _clock;
    private readonly IServiceNowService _serviceNow;

    public RejectRequestHandler(IProvisioningRequestRepository repo, IAuditLogger audit, IClock clock, IServiceNowService serviceNow)
    {
        _repo = repo;
        _audit = audit;
        _clock = clock;
        _serviceNow = serviceNow;
    }

    public async Task<Result> HandleAsync(RejectCommand cmd, CancellationToken ct)
    {
        var request = await _repo.GetAsync(cmd.RequestId, ct);
        if (request is null) return Result.Failure("request.not_found");

        var reject = request.Reject(cmd.ApproverUpn, cmd.Reason, _clock.UtcNow);
        if (reject.IsFailure) return reject;

        await _repo.UpdateAsync(request, ct);
        await _audit.LogAsync(request.Id, "Rejected", cmd.ApproverUpn, new { reason = cmd.Reason }, ct);
        return Result.Success();
    }
}
