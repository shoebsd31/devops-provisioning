using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Graph;
using ProvisioningCopilot.Application.Commands;
using ProvisioningCopilot.Application.Interfaces;
using ProvisioningCopilot.Application.Queries;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Interfaces;
using ProvisioningCopilot.Infrastructure.AiFoundry;
using ProvisioningCopilot.Infrastructure.AzureDevOps;
using ProvisioningCopilot.Infrastructure.CostEstimation;
using ProvisioningCopilot.Infrastructure.Data;
using ProvisioningCopilot.Infrastructure.EntraId;
using ProvisioningCopilot.Infrastructure.Graph;
using ProvisioningCopilot.Infrastructure.ServiceNow;
using ProvisioningCopilot.Infrastructure.Teams;

namespace ProvisioningCopilot.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProvisioningInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AiClassificationOptions>(config.GetSection("AiFoundry"));
        services.Configure<AzureDevOpsOptions>(config.GetSection("AzureDevOps"));
        services.Configure<EntraIdOptions>(config.GetSection("EntraId"));
        services.Configure<ServiceNowOptions>(config.GetSection("ServiceNow"));
        services.Configure<TeamsOptions>(config.GetSection("Teams"));

        var budget = config.GetSection("BudgetCeilings").Get<BudgetPolicyOptions>() ?? new BudgetPolicyOptions();
        services.AddSingleton(budget);
        services.AddSingleton<IBudgetPolicy, BudgetPolicy>();
        services.AddSingleton<IPermissionAllowList, PermissionAllowList>();
        services.AddSingleton<ITierClassifier, TierClassifier>();
        services.AddSingleton<IClock, SystemClock>();

        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(config.GetConnectionString("DefaultConnection")));
        services.AddScoped<IProvisioningRequestRepository, ProvisioningRequestRepository>();
        services.AddScoped<IAuditLogger, EfAuditLogger>();

        services.AddHttpClient<IAiClassificationService, AiClassificationService>();
        services.AddHttpClient<IAzureDevOpsPipelineService, AzureDevOpsPipelineService>();
        services.AddHttpClient<IServiceNowService, ServiceNowService>();
        services.AddHttpClient<ITeamsNotificationService, TeamsNotificationService>();

        services.AddSingleton<ICostEstimationService, AzureCostEstimationService>();

        services.AddSingleton(sp => new GraphServiceClient(new DefaultAzureCredential()));
        services.AddScoped<IEntraIdService, EntraIdService>();
        services.AddScoped<IGraphPermissionService, GraphPermissionService>();

        services.AddScoped<CreateProvisioningRequestHandler>();
        services.AddScoped<ApproveRequestHandler>();
        services.AddScoped<RejectRequestHandler>();
        services.AddScoped<TriggerProvisioningHandler>();
        services.AddScoped<RequestPermissionsHandler>();
        services.AddScoped<GetRequestStatusHandler>();
        services.AddScoped<GetUserRequestsHandler>();

        return services;
    }
}
