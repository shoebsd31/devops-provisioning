using CSharpFunctionalExtensions;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Errors;
using ProvisioningCopilot.Domain.ValueObjects;

namespace ProvisioningCopilot.Domain.Entities;

public sealed class ProvisioningRequest
{
    private readonly List<string> _graphPermissions = new();

    public Guid Id { get; }
    public ProjectName Project { get; }
    public EnvironmentType Environment { get; }
    public TemplateType Template { get; }
    public RequestStatus Status { get; private set; }
    public ApprovalTier Tier { get; private set; }
    public RiskLevel Risk { get; private set; }
    public string RequestedBy { get; }
    public string? ApprovedBy { get; private set; }
    public string? RejectionReason { get; private set; }
    public CostEstimate? EstimatedCost { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public string Region { get; }
    public int ExtensionCount { get; private set; }
    public IReadOnlyCollection<string> GraphPermissions => _graphPermissions;

    private ProvisioningRequest(Guid id, ProjectName project, EnvironmentType env, TemplateType template, string requestedBy, string region, DateTimeOffset createdAt)
    {
        Id = id;
        Project = project;
        Environment = env;
        Template = template;
        RequestedBy = requestedBy;
        Region = region;
        CreatedAt = createdAt;
        Status = RequestStatus.Draft;
        if (env == EnvironmentType.Poc)
        {
            ExpiresAt = createdAt.AddDays(30);
        }
    }

    public static Result<ProvisioningRequest> Create(ProjectName project, EnvironmentType env, TemplateType template, string requestedBy, string region, DateTimeOffset now, IEnumerable<string>? graphPermissions = null)
    {
        if (string.IsNullOrWhiteSpace(requestedBy))
        {
            return Result.Failure<ProvisioningRequest>(DomainErrors.Request.InvalidState);
        }

        var request = new ProvisioningRequest(Guid.NewGuid(), project, env, template, requestedBy, region, now);
        foreach (var perm in graphPermissions ?? Array.Empty<string>())
        {
            request._graphPermissions.Add(perm);
        }

        return request;
    }

    public Result SetCostEstimate(CostEstimate estimate, decimal monthlyCeiling)
    {
        if (Status != RequestStatus.Draft && Status != RequestStatus.PendingApproval)
        {
            return Result.Failure(DomainErrors.Request.InvalidState);
        }

        if (!estimate.IsWithinBudget(monthlyCeiling))
        {
            return Result.Failure(DomainErrors.Request.BudgetExceeded);
        }

        EstimatedCost = estimate;
        Status = RequestStatus.PendingApproval;
        return Result.Success();
    }

    public Result ClassifyTier(ApprovalTier tier, RiskLevel risk)
    {
        if (Status is RequestStatus.Completed or RequestStatus.Rejected)
        {
            return Result.Failure(DomainErrors.Request.InvalidState);
        }

        Tier = tier;
        Risk = risk;
        return Result.Success();
    }

    public Result AutoApprove(DateTimeOffset now) =>
        Tier != ApprovalTier.Tier1AutoApprove
            ? Result.Failure(DomainErrors.Request.InvalidState)
            : ApproveInternal("SYSTEM_AUTO_APPROVE", now);

    public Result Approve(string approverUpn, DateTimeOffset now) =>
        string.IsNullOrWhiteSpace(approverUpn)
            ? Result.Failure(DomainErrors.Request.InvalidState)
            : ApproveInternal(approverUpn, now);

    private Result ApproveInternal(string approverUpn, DateTimeOffset now)
    {
        if (Status != RequestStatus.PendingApproval)
        {
            return Result.Failure(DomainErrors.Request.AlreadyDecided);
        }

        ApprovedBy = approverUpn;
        ApprovedAt = now;
        Status = RequestStatus.Approved;
        return Result.Success();
    }

    public Result Reject(string approverUpn, string reason, DateTimeOffset now)
    {
        if (Status != RequestStatus.PendingApproval)
        {
            return Result.Failure(DomainErrors.Request.AlreadyDecided);
        }

        ApprovedBy = approverUpn;
        ApprovedAt = now;
        RejectionReason = reason;
        Status = RequestStatus.Rejected;
        return Result.Success();
    }

    public Result MarkProvisioning() => Transition(RequestStatus.Approved, RequestStatus.Provisioning);

    public Result MarkCompleted(DateTimeOffset now)
    {
        var r = Transition(RequestStatus.Provisioning, RequestStatus.Completed);
        if (r.IsSuccess) CompletedAt = now;
        return r;
    }

    public Result MarkFailed() =>
        Status is RequestStatus.Provisioning or RequestStatus.Approved
            ? Result.Success().Tap(() => Status = RequestStatus.Failed)
            : Result.Failure(DomainErrors.Request.InvalidState);

    private Result Transition(RequestStatus expected, RequestStatus next)
    {
        if (Status != expected) return Result.Failure(DomainErrors.Request.InvalidState);
        Status = next;
        return Result.Success();
    }

    public Result ExtendPoc(int days, int maxExtensions)
    {
        if (Environment != EnvironmentType.Poc || Status != RequestStatus.Completed || ExpiresAt is null)
        {
            return Result.Failure(DomainErrors.Request.InvalidState);
        }

        if (ExtensionCount >= maxExtensions)
        {
            return Result.Failure(DomainErrors.Request.ExtensionLimitReached);
        }

        ExpiresAt = ExpiresAt.Value.AddDays(days);
        ExtensionCount++;
        return Result.Success();
    }

    public void MarkExpired() => Status = RequestStatus.Expired;
    public void MarkCleanedUp() => Status = RequestStatus.CleanedUp;
}
