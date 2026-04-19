using CSharpFunctionalExtensions;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Queries;

public sealed class GetRequestStatusHandler
{
    private readonly IProvisioningRequestRepository _repo;

    public GetRequestStatusHandler(IProvisioningRequestRepository repo) => _repo = repo;

    public async Task<Result<RequestStatusDto>> HandleAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _repo.GetAsync(requestId, ct);
        if (request is null) return Result.Failure<RequestStatusDto>("request.not_found");

        return new RequestStatusDto(
            request.Id,
            request.Status.ToString(),
            null,
            Array.Empty<string>(),
            null,
            request.ExpiresAt);
    }
}
