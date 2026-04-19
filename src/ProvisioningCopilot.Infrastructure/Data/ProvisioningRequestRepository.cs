using Microsoft.EntityFrameworkCore;
using ProvisioningCopilot.Domain.Entities;
using ProvisioningCopilot.Domain.Enums;
using ProvisioningCopilot.Domain.Interfaces;
using ProvisioningCopilot.Domain.ValueObjects;
using ProvisioningCopilot.Infrastructure.Data.Entities;

namespace ProvisioningCopilot.Infrastructure.Data;

public sealed class ProvisioningRequestRepository : IProvisioningRequestRepository
{
    private readonly AppDbContext _db;

    public ProvisioningRequestRepository(AppDbContext db) => _db = db;

    public async Task<ProvisioningRequest?> GetAsync(Guid id, CancellationToken ct)
    {
        var row = await _db.ProvisioningRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        return row is null ? null : Rehydrate(row);
    }

    public async Task<IReadOnlyList<ProvisioningRequest>> GetByUserAsync(string upn, CancellationToken ct)
    {
        var rows = await _db.ProvisioningRequests.Where(x => x.RequestedBy == upn).ToListAsync(ct);
        return rows.Select(Rehydrate).ToList();
    }

    public async Task<IReadOnlyList<ProvisioningRequest>> GetExpiringAsync(DateTimeOffset before, CancellationToken ct)
    {
        var rows = await _db.ProvisioningRequests
            .Where(x => x.ExpiresAt != null && x.ExpiresAt <= before && x.Status == nameof(RequestStatus.Completed))
            .ToListAsync(ct);
        return rows.Select(Rehydrate).ToList();
    }

    public async Task AddAsync(ProvisioningRequest request, CancellationToken ct)
    {
        _db.ProvisioningRequests.Add(ToRow(request));
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ProvisioningRequest request, CancellationToken ct)
    {
        var existing = await _db.ProvisioningRequests.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new InvalidOperationException($"Request {request.Id} not found.");

        CopyToRow(request, existing);
        await _db.SaveChangesAsync(ct);
    }

    private static ProvisioningRequestRow ToRow(ProvisioningRequest r)
    {
        var row = new ProvisioningRequestRow { Id = r.Id, CreatedAt = r.CreatedAt };
        CopyToRow(r, row);
        return row;
    }

    private static void CopyToRow(ProvisioningRequest r, ProvisioningRequestRow row)
    {
        row.ProjectName = r.Project.Value;
        row.EnvironmentType = r.Environment.ToString();
        row.TemplateType = r.Template.ToString();
        row.Status = r.Status.ToString();
        row.ApprovalTier = r.Tier.ToString();
        row.RiskLevel = r.Risk.ToString();
        row.EstimatedMonthlyCostEur = r.EstimatedCost?.MonthlyAmount;
        row.RequestedBy = r.RequestedBy;
        row.ApprovedBy = r.ApprovedBy;
        row.RejectionReason = r.RejectionReason;
        row.ApprovedAt = r.ApprovedAt;
        row.CompletedAt = r.CompletedAt;
        row.ExpiresAt = r.ExpiresAt;
        row.Region = r.Region;
        row.ExtensionCount = r.ExtensionCount;
        row.GraphPermissionsCsv = string.Join(',', r.GraphPermissions);
    }

    private static ProvisioningRequest Rehydrate(ProvisioningRequestRow row)
    {
        var projectResult = ProjectName.Create(row.ProjectName);
        if (projectResult.IsFailure) throw new InvalidOperationException(projectResult.Error);

        var env = Enum.Parse<EnvironmentType>(row.EnvironmentType);
        var template = Enum.Parse<TemplateType>(row.TemplateType);
        var perms = string.IsNullOrWhiteSpace(row.GraphPermissionsCsv) ? Array.Empty<string>() : row.GraphPermissionsCsv.Split(',');
        var requestResult = ProvisioningRequest.Create(projectResult.Value, env, template, row.RequestedBy, row.Region, row.CreatedAt, perms);
        if (requestResult.IsFailure) throw new InvalidOperationException(requestResult.Error);
        return requestResult.Value;
    }
}
