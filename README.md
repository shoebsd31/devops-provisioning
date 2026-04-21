# Azure Provisioning Copilot

AI-powered self-service Azure provisioning via M365 Copilot. See
[`docs/PRD.md`](docs/PRD.md) for the full product requirements document and
phase-by-phase implementation spec.

## Repository layout

```
AzureProvisioningCopilot.slnx
src/
  ProvisioningCopilot.Domain/         # Entities, value objects, domain rules
  ProvisioningCopilot.Application/    # CQRS handlers, validators, services
  ProvisioningCopilot.Infrastructure/ # Azure, Graph, SQL, AI Foundry, ServiceNow, Teams
  ProvisioningCopilot.McpServer/      # ASP.NET Core MCP host exposing the four tools
  ProvisioningCopilot.ExpiryFunction/ # Daily POC expiry timer
tests/
  ProvisioningCopilot.Domain.Tests/
  ProvisioningCopilot.Application.Tests/
infra/
  modules/                            # Bicep modules (one folder per template)
  templates/                          # App registration manifests
  pipelines/provision-resources.yml   # Azure DevOps pipeline
docs/PRD.md                           # Product requirements document
```

## Architecture overview

- .NET 10 / C# 13, DDD + CQRS, CSharpFunctionalExtensions `Result<T>` everywhere.
- MCP Apps SDK exposing four tools: `provision_environment`, `check_status`,
  `request_permissions`, `my_projects`.
- Bicep modules published to ACR and deployed via an Azure DevOps pipeline.
- Classification via Azure AI Foundry (OpenAI chat deployment).
- Audit trail + approvals persisted in Azure SQL via EF Core.

## Getting started

### Prerequisites

- .NET 10 SDK
- Azure CLI (for publishing Bicep modules)

### Build & test

From the repo root:

```
dotnet restore AzureProvisioningCopilot.slnx
dotnet build AzureProvisioningCopilot.slnx
dotnet test
```

Package sources are pinned in the repo-root `nuget.config` to `nuget.org` only.

### Run the MCP server

```
dotnet run --project src/ProvisioningCopilot.McpServer
```

Before first run, update `src/ProvisioningCopilot.McpServer/appsettings.json` with
your tenant, AI Foundry endpoint, Azure DevOps org/pipeline, and Key Vault URIs.

### Run the expiry function (local)

```
dotnet run --project src/ProvisioningCopilot.ExpiryFunction
```

### Publish Bicep modules

```
az bicep publish --file infra/modules/function-app-storage-kv/main.bicep \
  --target br:ctnbicepregistry.azurecr.io/bicep/modules/function-app-storage-kv:1.0.0
```

### Troubleshooting

**`error : Failed to read NuGet.Config ... Access to the path 'C:\Program Files (x86)\NuGet\Config\...' is denied.`**

The local `Users` group is missing read access on the machine-wide NuGet config
directory. Use the repo-local config explicitly (must be repeated every build —
`Directory.Build.props` is ignored by the Azure Functions Worker SDK's generated
sub-project):

```
dotnet build --configfile nuget.config
```

## Conventions

- 150-line limit per `.cs` file (excluding `using` and blank lines).
- Never throw for business rules - return `Result` / `Result<T>`.
- No paid NuGet packages. No Docker.
- Solution format: `.slnx` (.NET 10).
