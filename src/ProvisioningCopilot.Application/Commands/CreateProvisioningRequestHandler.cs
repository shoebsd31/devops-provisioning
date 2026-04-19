using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using ProvisioningCopilot.Application.DTOs;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;
using ProvisioningCopilot.Domain.ValueObjects;

namespace ProvisioningCopilot.Application.Commands;

public sealed class CreateProvisioningRequestHandler
{
    private readonly IAiClassificationService _classifier;
    private readonly ICostEstimationService _costEstimator;
    private readonly ITierClassifier _tierClassifier;
    private readonly IBudgetPolicy _budget;
    private readonly IProvisioningRequestRepository _repo;
    private readonly IServiceNowService _serviceNow;
    private readonly ITeamsNotificationService _teams;
    private readonly TriggerProvisioningHandler _trigger;
    private readonly IAuditLogger _audit;
    private readonly IClock _clock;
    private readonly ILogger<CreateProvisioningRequestHandler> _log;

    public CreateProvisioningRequestHandler(
        IAiClassificationService classifier,
        ICostEstimationService costEstimator,
        ITierClassifier tierClassifier,
        IBudgetPolicy budget,
        IProvisioningRequestRepository repo,
        IServiceNowService serviceNow,
        ITeamsNotificationService teams,
        TriggerProvisioningHandler trigger,
        IAuditLogger audit,
        IClock clock,
        ILogger<CreateProvisioningRequestHandler> log)
    {
        _classifier = classifier;
        _costEstimator = costEstimator;
        _tierClassifier = tierClassifier;
        _budget = budget;
        _repo = repo;
        _serviceNow = serviceNow;
        _teams = teams;
        _trigger = trigger;
        _audit = audit;
        _clock = clock;
        _log = log;
    }

    public async Task<Result<ProvisioningPlanDto>> HandleAsync(CreateProvisioningRequestCommand cmd, CancellationToken ct)
    {
        var classification = await _classifier.ClassifyAsync(cmd.Description, ct);
        if (classification.IsFailure) return Result.Failure<ProvisioningPlanDto>(classification.Error);

        var c = classification.Value;
        var projectResult = ProjectName.Create(cmd.ProjectName ?? c.ProjectName);
        if (projectResult.IsFailure) return Result.Failure<ProvisioningPlanDto>(projectResult.Error);

        var env = !string.IsNullOrWhiteSpace(cmd.EnvironmentType) && Enum.TryParse<EnvironmentType>(cmd.EnvironmentType, ignoreCase: true, out var parsed)
            ? parsed
            : c.Environment;

        var region = cmd.Region ?? "westeurope";
        var requestResult = ProvisioningRequest.Create(projectResult.Value, env, c.Template, cmd.RequestedBy, region, _clock.UtcNow, c.GraphPermissions);
        if (requestResult.IsFailure) return Result.Failure<ProvisioningPlanDto>(requestResult.Error);

        var request = requestResult.Value;
        var costResult = await _costEstimator.EstimateAsync(c.Template, env, region, ct);
        if (costResult.IsFailure) return Result.Failure<ProvisioningPlanDto>(costResult.Error);

        var ceiling = _budget.GetMonthlyCeiling(env);
        var setCost = request.SetCostEstimate(costResult.Value, ceiling);
        if (setCost.IsFailure) return Result.Failure<ProvisioningPlanDto>(setCost.Error);

        var (tier, risk) = _tierClassifier.Classify(request);
        request.ClassifyTier(tier, risk);

        await _repo.AddAsync(request, ct);
        await _audit.LogAsync(request.Id, "RequestCreated", cmd.RequestedBy, new { tier, risk, template = c.Template.ToString() }, ct);

        var ticketResult = await _serviceNow.CreateTicketAsync(request, ct);
        if (ticketResult.IsFailure) _log.LogWarning("ServiceNow ticket creation failed: {Error}", ticketResult.Error);

        if (tier == ApprovalTier.Tier1AutoApprove)
        {
            var approved = request.AutoApprove(_clock.UtcNow);
            if (approved.IsSuccess)
            {
                await _repo.UpdateAsync(request, ct);
                await _audit.LogAsync(request.Id, "AutoApproved", "SYSTEM", null, ct);
                await _trigger.HandleAsync(new TriggerProvisioningCommand(request.Id), ct);
            }
        }
        else
        {
            var group = tier == ApprovalTier.Tier3MultiApproval ? ApproverGroup.Security : ApproverGroup.Infra;
            await _teams.SendApprovalCardAsync(request, group, ct);
        }

        return Map(request);
    }

    private static ProvisioningPlanDto Map(ProvisioningRequest r) => new(
        r.Id,
        r.Project.Value,
        r.Environment.ToString(),
        TemplateCatalog.ToSlug(r.Template),
        r.Tier.ToString(),
        r.Risk.ToString(),
        r.EstimatedCost?.MonthlyAmount ?? 0m,
        r.EstimatedCost?.LowEstimate ?? 0m,
        r.EstimatedCost?.HighEstimate ?? 0m,
        r.GraphPermissions.ToList(),
        TemplateCatalog.PlannedResources(r.Template),
        r.ExpiresAt,
        r.Status.ToString()
    );
}
