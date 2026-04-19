using System.Text.Json;
using ProvisioningCopilot.Domain.Interfaces;
using ProvisioningCopilot.Infrastructure.Data.Entities;

namespace ProvisioningCopilot.Infrastructure.Data;

public sealed class EfAuditLogger : IAuditLogger
{
    private readonly AppDbContext _db;

    public EfAuditLogger(AppDbContext db) => _db = db;

    public async Task LogAsync(Guid? requestId, string action, string performedBy, object? details, CancellationToken ct)
    {
        var row = new AuditLogRow
        {
            RequestId = requestId,
            Action = action,
            PerformedBy = performedBy,
            Details = details is null ? null : JsonSerializer.Serialize(details),
            Timestamp = DateTimeOffset.UtcNow
        };

        _db.AuditLog.Add(row);
        await _db.SaveChangesAsync(ct);
    }
}
