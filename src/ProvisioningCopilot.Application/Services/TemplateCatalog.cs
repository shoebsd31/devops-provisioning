using ProvisioningCopilot.Domain.Enums;

namespace ProvisioningCopilot.Application.Services;

public static class TemplateCatalog
{
    public static string ToSlug(TemplateType template) => template switch
    {
        TemplateType.FunctionAppStorageKv => "function-app-storage-kv",
        TemplateType.ApiAngularSqlStorageKv => "api-angular-sql-storage-kv",
        TemplateType.ApiAngularDataverseSharepoint => "api-angular-dataverse-sharepoint",
        TemplateType.ApiAngularAiStack => "api-angular-ai-stack",
        TemplateType.ApiAngularContentUnderstanding => "api-angular-content-understanding",
        _ => throw new ArgumentOutOfRangeException(nameof(template))
    };

    public static IReadOnlyList<string> PlannedResources(TemplateType template) => template switch
    {
        TemplateType.FunctionAppStorageKv => new[] { "Resource Group", "Storage Account", "App Service Plan", "Function App", "Key Vault", "Application Insights", "Log Analytics Workspace", "App Registration", "Service Principal" },
        TemplateType.ApiAngularSqlStorageKv => new[] { "Resource Group", "Storage Account", "App Service Plan", "API App Service", "Web App Service", "SQL Server", "SQL Database", "Key Vault", "Application Insights", "Log Analytics", "App Registration" },
        TemplateType.ApiAngularDataverseSharepoint => new[] { "Resource Group", "Storage Account", "App Service Plan", "API App Service", "Web App Service", "Key Vault", "Application Insights", "Log Analytics", "App Registration (with Graph scopes)" },
        TemplateType.ApiAngularAiStack => new[] { "Resource Group", "Storage Account", "App Service Plan", "API App Service", "Web App Service", "Key Vault", "Application Insights", "Log Analytics", "Azure AI Search", "Document Intelligence", "App Registration" },
        TemplateType.ApiAngularContentUnderstanding => new[] { "Resource Group", "Storage Account", "App Service Plan", "API App Service", "Web App Service", "Key Vault", "Application Insights", "Log Analytics", "Azure AI Services (multi-service)", "App Registration" },
        _ => Array.Empty<string>()
    };

    public static (decimal low, decimal mid, decimal high) PocEstimate(TemplateType template) => template switch
    {
        TemplateType.FunctionAppStorageKv => (12m, 18m, 25m),
        TemplateType.ApiAngularSqlStorageKv => (30m, 45m, 60m),
        TemplateType.ApiAngularDataverseSharepoint => (20m, 30m, 40m),
        TemplateType.ApiAngularAiStack => (50m, 75m, 100m),
        TemplateType.ApiAngularContentUnderstanding => (40m, 60m, 80m),
        _ => (0m, 0m, 0m)
    };
}
