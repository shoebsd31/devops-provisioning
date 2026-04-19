using ProvisioningCopilot.Domain.Interfaces;

namespace ProvisioningCopilot.Application.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
