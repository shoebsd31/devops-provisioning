using Microsoft.Extensions.DependencyInjection;
using ProvisioningCopilot.McpServer.Tools;

namespace ProvisioningCopilot.McpServer.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMcpServerWithTools(this IServiceCollection services)
    {
        services.AddMcpServer()
            .WithHttpTransport()
            .WithTools<ProvisionTool>()
            .WithTools<StatusTool>()
            .WithTools<PermissionTool>()
            .WithTools<DashboardTool>();
        return services;
    }
}
