# Azure Provisioning Copilot — Product Requirements Document

> **Version:** 1.0  
> **Last Updated:** 2026-04-15  
> **Status:** Draft  
> **Author:** Platform Engineering Team  
> **Document Purpose:** This document serves as both the product requirements specification and the implementation guide for GitHub Copilot. Each phase contains detailed technical specifications, data models, API contracts, and file-by-file implementation instructions.

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [Problem Statement](#2-problem-statement)
3. [Solution Overview](#3-solution-overview)
4. [Architecture](#4-architecture)
5. [Technology Stack](#5-technology-stack)
6. [Naming Conventions & Standards](#6-naming-conventions--standards)
7. [Phase 1 — Foundation](#7-phase-1--foundation-weeks-14)
8. [Phase 2 — POC Self-Service](#8-phase-2--poc-self-service-weeks-58)
9. [Phase 3 — Full Lifecycle](#9-phase-3--full-lifecycle-weeks-912)
10. [Phase 4 — Optimization](#10-phase-4--optimization-ongoing)
11. [Security & Compliance](#11-security--compliance)
12. [Cost Governance](#12-cost-governance)
13. [Observability](#13-observability)
14. [Appendix](#14-appendix)

---

## 1. Executive Summary

### What We Are Building

An AI-powered self-service infrastructure provisioning system that allows development teams to request, get approved, and receive fully provisioned Azure environments — including app registrations, service principals, resources, Key Vault secrets, and RBAC assignments — through a conversational interface in Microsoft 365 Copilot.

### Key Outcomes

| Metric | Current State | Target State |
|--------|--------------|--------------|
| Provisioning time | ~5 business days | < 1 hour (POC), < 1 day (dev/QA) |
| Manual follow-ups per request | 2-3 average | Zero |
| App registration governance | Ad-hoc naming, no tagging | Enforced convention, full tagging |
| Cost visibility | After provisioning | Pre-provisioning estimate |
| POC cleanup | Manual / forgotten | Auto-expiry with TTL |
| Compliance evidence | Manual collection | Auto-generated audit trail |
| ServiceNow tickets | Manually created | Auto-created, bi-directional sync |

---

## 2. Problem Statement

### Current Workflow (Pain Points)

1. Developer creates a ServiceNow ticket describing the desired Azure architecture.
2. Infra team picks up the ticket (average 3-5 days wait).
3. Infra team creates an app registration and service principal manually in Azure portal.
4. Service principal credentials are shared with the DevOps team (often via ticket or email).
5. DevOps team creates resources using Azure DevOps pipelines with the provided SP.
6. DevOps team discovers they need Graph permissions (e.g., `Sites.Selected` for SharePoint).
7. DevOps team creates another ServiceNow ticket for Graph permission grants.
8. Infra team picks up the permission ticket (another 2-5 days).
9. Developer often has to schedule a meeting to expedite.

### Root Causes

- **No self-service path** — every request requires infra team intervention.
- **No templating** — each request is treated as unique, even for common patterns.
- **No naming convention** — 100+ app registrations with inconsistent naming.
- **No cost estimation** — teams don't know cost implications until after provisioning.
- **No auto-expiry** — POC resources accumulate in the shared subscription.
- **DevOps team has no access to Entra ID app registrations** — can't self-serve even basic permission needs.

---

## 3. Solution Overview

### Architecture Layers

```
┌─────────────────────────────────────────────────────────────┐
│ LAYER 1: Interaction                                         │
│ M365 Copilot (MCP App) │ Teams Adaptive Cards │ ServiceNow  │
├─────────────────────────────────────────────────────────────┤
│ LAYER 2: AI Agent                                            │
│ Classify │ Validate │ Estimate Cost │ Generate IaC           │
├─────────────────────────────────────────────────────────────┤
│ LAYER 3: Policy & Governance                                 │
│ Template Catalog │ Naming Engine │ Budget Policy │ Compliance│
├─────────────────────────────────────────────────────────────┤
│ LAYER 4: Approval                                            │
│ Auto-Approve (POC) │ Single Approval │ Multi-Approval        │
├─────────────────────────────────────────────────────────────┤
│ LAYER 5: Provisioning                                        │
│ Azure DevOps Pipeline │ Entra ID │ Bicep/TF │ Key Vault     │
├─────────────────────────────────────────────────────────────┤
│ LAYER 6: Observability & Lifecycle                           │
│ Cost Alerts │ Tag Audit │ POC Expiry │ Compliance Log        │
└─────────────────────────────────────────────────────────────┘
```

### Approval Tier Routing

| Tier | Criteria | Approval | Target SLA |
|------|----------|----------|------------|
| Tier 1 — Auto-approve | POC + pre-approved template + budget ≤ €200/mo + no elevated Graph permissions | Automatic | < 15 minutes |
| Tier 2 — Single approval | Dev/QA/UAT + standard templates + moderate budget | One approver via Teams card | < 4 hours |
| Tier 3 — Multi-approval | Production OR elevated Graph permissions OR cross-tenant | Infra + Security teams | < 2 days |

---

## 4. Architecture

### System Context

```
Developer ──→ M365 Copilot (MCP App) ──→ .NET 10 MCP Server (Azure App Service)
                                              │
                    ┌─────────────────────────┼─────────────────────────┐
                    │                         │                         │
              Azure AI Foundry         Azure DevOps              Microsoft Graph
              (Classification)         (Pipelines)               (Entra ID / SP)
                    │                         │                         │
                    └─────────────────────────┼─────────────────────────┘
                                              │
                              ┌────────────────┼────────────────┐
                              │                │                │
                        ServiceNow        Teams Bot        Azure Monitor
                        (Audit)          (Approvals)      (Observability)
```

### Hosting

| Component | Hosting | Notes |
|-----------|---------|-------|
| .NET 10 MCP Server | Azure App Service | Linked to Azure API Center + APIM |
| Bicep Template Registry | Azure Container Registry (ACR) | Bicep module registry |
| Provisioning State DB | Azure SQL Database | Request state, audit log |
| Secrets | Azure Key Vault | Per-project KV + central ops KV |
| Pipelines | Azure DevOps | YAML pipelines, parameterized |
| AI Model | Azure AI Foundry | Model via Foundry endpoint |

### API Management

The MCP Server is registered in **Azure API Center** for discoverability and linked to **Azure API Management** for:
- Rate limiting per team/user
- Request/response logging for audit
- OAuth 2.0 validation (Entra ID tokens)
- API versioning

---

## 5. Technology Stack

### Backend

| Technology | Version | Purpose |
|------------|---------|---------|
| .NET | 10.0 | MCP Server runtime |
| C# | 13 | Language |
| ASP.NET Core | 10.0 | Web framework |
| CSharpFunctionalExtensions | 8.x | Railway-oriented programming (Result, Maybe) |
| FluentValidation | 11.x | Request validation |
| Serilog | latest | Structured logging |
| Microsoft.Graph SDK | 5.x | Entra ID app registration automation |
| Azure.ResourceManager | latest | ARM management plane operations |
| Azure.Identity | latest | Managed identity auth |

### Infrastructure as Code

| Technology | Purpose |
|------------|---------|
| Bicep | Primary IaC language for Azure resources |
| Bicep module registry (ACR) | Versioned, reusable modules |
| Azure DevOps YAML pipelines | CI/CD for provisioning |

### AI / ML

| Technology | Purpose |
|------------|---------|
| Azure AI Foundry | LLM endpoint for natural language classification |
| Prompt engineering | Structured output for request classification |

### Frontend / Interaction

| Technology | Purpose |
|------------|---------|
| MCP Apps SDK | M365 Copilot integration with interactive widgets |
| Adaptive Cards | Teams approval cards |
| ServiceNow REST API | Ticket sync |

### Conventions

- **Solution format:** `.slnx` (new in .NET 10)
- **Architecture:** Domain-Driven Design with CQRS pattern
- **Error handling:** `Result<T>` and `Maybe<T>` — never throw for business rules
- **Async:** All I/O operations use `async/await`
- **File limit:** 150 lines per `.cs` file (excluding `using` and blank lines)
- **No paid NuGet packages** — no MediatR, no AutoMapper
- **No Docker** — deployed via Azure App Service directly

---

## 6. Naming Conventions & Standards

### Azure Resource Naming

**Pattern:** `{company}-{project}-{env}-{resourceType}-{region}-{instance}`

| Segment | Rules | Example |
|---------|-------|---------|
| company | 2-5 lowercase chars, abbreviation | `ctn` |
| project | 3-20 lowercase alphanumeric + hyphens | `invoice-svc` |
| env | One of: `poc`, `dev`, `qa`, `uat`, `prod` | `poc` |
| resourceType | Azure abbreviation (see table below) | `func` |
| region | Azure region abbreviation | `weu` |
| instance | 3-digit zero-padded | `001` |

**Resource type abbreviations:**

| Resource | Abbreviation |
|----------|-------------|
| Resource Group | `rg` |
| Function App | `func` |
| App Service | `app` |
| App Service Plan | `plan` |
| Storage Account | `st` (no hyphens, 24 char limit) |
| Key Vault | `kv` |
| SQL Server | `sql` |
| SQL Database | `sqldb` |
| Application Insights | `appi` |
| Log Analytics Workspace | `law` |
| App Registration | `appreg` |
| Service Principal | `sp` |
| AI Search | `srch` |
| Document Intelligence | `di` |
| AI Foundry Endpoint | `aif` |

**Storage account special rule:** Storage accounts don't allow hyphens and have a 24-character limit. Pattern: `{company}{project}{env}st{region}{instance}` — e.g., `ctninvoicesvcpocweu001`.

### App Registration Naming

**Pattern:** `{company}-{project}-{env}-appreg-{purpose}`

Example: `ctn-invoice-svc-poc-appreg-api`

Every app registration MUST have these tags in the Notes field (JSON):
```json
{
  "project": "invoice-svc",
  "environment": "poc",
  "owner": "john.doe@company.com",
  "costCenter": "CC-1234",
  "createdBy": "provisioning-copilot",
  "createdAt": "2026-04-15T10:30:00Z",
  "expiresAt": "2026-05-15T10:30:00Z",
  "requestId": "guid-here"
}
```

### Tagging Strategy

All Azure resources MUST have these tags:

| Tag Key | Required | Example |
|---------|----------|---------|
| `project` | Yes | `invoice-svc` |
| `environment` | Yes | `poc` |
| `owner` | Yes | `john.doe@company.com` |
| `costCenter` | Yes | `CC-1234` |
| `createdBy` | Yes | `provisioning-copilot` |
| `createdAt` | Yes | `2026-04-15` |
| `expiresAt` | POC only | `2026-05-15` |
| `requestId` | Yes | `guid` |
| `approvedBy` | Yes | `SYSTEM_AUTO_APPROVE` or UPN |

---

## 7. Phase 1 — Foundation (Weeks 1–4)

### Goal

Codify infrastructure best practices into reusable Bicep modules, establish the naming engine, and create the Azure DevOps pipelines that will be triggered by the AI agent in Phase 2. **No AI yet** — this phase is pure infrastructure automation.

### Deliverables

1. Bicep module registry with 5 template modules
2. Naming engine as a shared .NET class library
3. Azure DevOps YAML pipeline for parameterized provisioning
4. App registration automation via Microsoft Graph SDK
5. Azure SQL Database schema for request state tracking

---

### 7.1 Bicep Module Registry

**Location:** Azure Container Registry (ACR) as a Bicep module registry.

**Registry setup:**
```bash
az acr create --name ctnbicepregistry --resource-group ctn-platform-prod-rg-weu-001 --sku Basic
```

**Publishing modules:**
```bash
az bicep publish \
  --file ./modules/function-app-storage-kv/main.bicep \
  --target br:ctnbicepregistry.azurecr.io/bicep/modules/function-app-storage-kv:1.0.0
```

#### 7.1.1 Template 1: Function App + Storage + Key Vault (POC Fast-Track)

> **GitHub Copilot instruction:** This is the first template to implement. Create each file in the `infra/modules/function-app-storage-kv/` directory.

**File: `infra/modules/function-app-storage-kv/main.bicep`**

This module provisions:
- 1× Resource Group (created by the pipeline, not this module)
- 1× Storage Account (for Function App backend + general use)
- 1× App Service Plan (Consumption Y1 for POC, Elastic Premium EP1 for prod)
- 1× Function App (.NET 10 isolated worker)
- 1× Key Vault (RBAC-based access, no access policies)
- 1× Application Insights + Log Analytics Workspace
- RBAC assignments: Function App managed identity gets Key Vault Secrets User role
- Diagnostic settings: all resources send logs to the Log Analytics Workspace

**Parameters:**

```
param projectName string         // e.g., 'invoice-svc'
param environmentType string     // 'poc' | 'dev' | 'qa' | 'uat' | 'prod'
param location string            // e.g., 'westeurope'
param companyPrefix string       // e.g., 'ctn'
param instance string = '001'
param tags object                // must include all required tags
param ownerObjectId string       // AAD object ID of the project owner (for KV access)
param servicePrincipalObjectId string // SP object ID (for KV access from pipelines)
```

**Outputs:**

```
output resourceGroupName string
output functionAppName string
output storageAccountName string
output keyVaultName string
output keyVaultUri string
output appInsightsInstrumentationKey string
output appInsightsConnectionString string
output functionAppManagedIdentityPrincipalId string
```

**Sizing rules:**

| Resource | POC | Dev/QA | UAT/Prod |
|----------|-----|--------|----------|
| App Service Plan | Y1 (Consumption) | EP1 (Elastic Premium) | EP2 |
| Storage Account | Standard_LRS | Standard_LRS | Standard_ZRS |
| Key Vault | Standard | Standard | Premium |

**Security requirements (apply to ALL templates):**
- Storage: HTTPS only, TLS 1.2, no shared key access (use Entra ID auth)
- Key Vault: RBAC authorization (not access policies), purge protection enabled for prod
- Function App: HTTPS only, managed identity enabled, min TLS 1.2
- All resources: diagnostic settings sending to Log Analytics
- No public blob access on storage accounts

**Implementation notes for GitHub Copilot:**
- Use Bicep `existing` keyword to reference the Log Analytics workspace if it's shared
- Use `roleAssignment` resource type for RBAC, not `Microsoft.Authorization/roleAssignments` directly
- The Key Vault Secrets User built-in role ID is `4633458b-17de-408a-b874-0445c86b69e6`
- Use `union()` to merge user-provided tags with system tags
- Storage account names must remove hyphens: use `replace()` function

---

#### 7.1.2 Template 2: .NET API + Angular + SQL + Storage + Key Vault

> **GitHub Copilot instruction:** Create files in `infra/modules/api-angular-sql-storage-kv/`.

This module provisions everything from Template 1, plus:
- 1× App Service (for the .NET API)
- 1× App Service (for the Angular static web app — or Static Web App resource)
- 1× SQL Server (with Entra-only auth, no SQL auth)
- 1× SQL Database
- Networking: API app's managed identity gets SQL db_datareader + db_datawriter
- RBAC: API managed identity gets Storage Blob Data Contributor

**Additional parameters:**
```
param sqlAdminGroupObjectId string  // AAD group for SQL admin
param sqlDatabaseSku string = 'Basic'  // Basic for POC, S1 for prod
```

**SQL Server requirements:**
- Entra ID-only authentication (disable SQL auth)
- Admin set to an AAD group (not individual user)
- Auditing enabled, logs to Log Analytics
- TDE enabled (default)
- Firewall: allow Azure services only, no public IP ranges for POC

---

#### 7.1.3 Template 3: .NET API + Angular + Dataverse + SharePoint

> **GitHub Copilot instruction:** Create files in `infra/modules/api-angular-dataverse-sharepoint/`.

This module provisions:
- Same base as Template 2 (minus SQL)
- No additional Azure resources beyond App Service + Storage + KV + AppInsights
- The key difference is in the **app registration**: it needs Graph permissions for SharePoint (`Sites.Selected`) and Dataverse access

**App registration manifest requirements:**
```json
{
  "requiredResourceAccess": [
    {
      "resourceAppId": "00000003-0000-0000-c000-000000000000",
      "resourceAccess": [
        { "id": "883ea226-0bf2-4a8f-9f9d-92c9162a727d", "type": "Role" },
        { "id": "e1fe6dd8-ba31-4d61-89e7-88639da4683d", "type": "Scope" }
      ]
    },
    {
      "resourceAppId": "00000007-0000-0000-c000-000000000000",
      "resourceAccess": [
        { "id": "78ce3f0f-a1ce-49c2-8cde-64b5c0896db4", "type": "Scope" }
      ]
    }
  ]
}
```

**Note:** `Sites.Selected` (`883ea226...`) requires admin consent AND a subsequent call to grant access to specific SharePoint sites. The provisioning pipeline must document this as a post-provisioning step.

---

#### 7.1.4 Template 4: .NET API + Angular + AI Foundry + AI Search + Document Intelligence

> **GitHub Copilot instruction:** Create files in `infra/modules/api-angular-ai-stack/`.

Additional resources:
- 1× Azure AI Search (Basic SKU for POC, Standard for prod)
- 1× Azure AI Document Intelligence (S0)
- 1× Azure AI Foundry endpoint (connection configuration)
- RBAC: API managed identity gets Cognitive Services OpenAI User on AI Foundry, Search Index Data Contributor on AI Search, Cognitive Services User on Document Intelligence

**Parameters:**
```
param aiFoundryEndpoint string          // provided by user or central config
param aiFoundryModelDeploymentName string
param aiSearchSku string = 'basic'
```

---

#### 7.1.5 Template 5: .NET API + Angular + Content Understanding Framework

> **GitHub Copilot instruction:** Create files in `infra/modules/api-angular-content-understanding/`.

This is similar to Template 4 but uses the Content Understanding Framework preview. Provision:
- Same base as Template 2 (minus SQL)
- 1× Azure AI Services (multi-service resource for Content Understanding)
- Configuration for Content Understanding schemas stored in Key Vault

---

### 7.2 Naming Engine (.NET Class Library)

> **GitHub Copilot instruction:** Create a shared class library `ProvisioningCopilot.Domain` with the naming engine.

**File: `src/ProvisioningCopilot.Domain/ValueObjects/ResourceName.cs`**

```csharp
// Factory method that generates a compliant resource name
// Input: company prefix, project name, environment, resource type, region, instance
// Output: Result<ResourceName> with the formatted name
// Rules:
//   - Storage accounts: remove hyphens, max 24 chars, all lowercase
//   - Key Vaults: max 24 chars
//   - All others: use hyphen-separated segments
//   - Validate against Azure naming rules per resource type
```

**File: `src/ProvisioningCopilot.Domain/ValueObjects/TagSet.cs`**

```csharp
// Value object that ensures all required tags are present
// Factory method validates: project, environment, owner, costCenter, createdBy, createdAt, requestId
// For POC: also validates expiresAt is set and <= 60 days from createdAt
```

---

### 7.3 Azure DevOps Pipeline

> **GitHub Copilot instruction:** Create file `infra/pipelines/provision-resources.yml`

**Pipeline design:**

```yaml
# Parameterized pipeline triggered by the MCP Server via Azure DevOps REST API
# Parameters are passed as templateParameters in the pipeline run request

trigger: none  # Only triggered via API

parameters:
  - name: templateName
    type: string
    values:
      - function-app-storage-kv
      - api-angular-sql-storage-kv
      - api-angular-dataverse-sharepoint
      - api-angular-ai-stack
      - api-angular-content-understanding
  - name: projectName
    type: string
  - name: environmentType
    type: string
    values: [poc, dev, qa, uat, prod]
  - name: location
    type: string
    default: westeurope
  - name: companyPrefix
    type: string
    default: ctn
  - name: ownerObjectId
    type: string
  - name: servicePrincipalObjectId
    type: string
  - name: requestId
    type: string
  - name: tags
    type: string  # JSON-encoded tags object
```

**Pipeline stages:**

```
Stage 1: Validate
  - Lint Bicep templates
  - Validate parameter values against naming rules
  - Run what-if deployment (preview changes)
  - Post validation results back to MCP Server via webhook

Stage 2: Deploy Resource Group
  - Create resource group with naming convention
  - Apply required tags
  - Apply Azure Policy assignments

Stage 3: Deploy Resources
  - Deploy Bicep module from ACR registry
  - Use the parameterized template
  - Capture all outputs (resource names, connection strings, etc.)

Stage 4: Configure RBAC
  - Assign RBAC roles for managed identities
  - Assign RBAC for the service principal (Key Vault access)
  - Assign RBAC for the project owner (Reader on RG)

Stage 5: Store Secrets
  - Store connection strings in Key Vault
  - Store app registration client secret/certificate in Key Vault
  - Store any generated passwords in Key Vault

Stage 6: Notify
  - POST results back to MCP Server callback URL
  - Include: all resource names, Key Vault URI, connection string references
```

**Service connection:** The pipeline uses a dedicated service principal (`ctn-platform-provisioning-sp`) with:
- Contributor role on the target subscription
- User Access Administrator role (for RBAC assignments)
- Application.ReadWrite.All Graph permission (for app registration creation)

---

### 7.4 App Registration Automation

> **GitHub Copilot instruction:** Create `src/ProvisioningCopilot.Infrastructure/EntraId/EntraIdService.cs`

**Implementation requirements:**

1. **Create app registration** via `POST /applications` in Microsoft Graph:
   - Set `displayName` using naming convention
   - Set `notes` field with JSON metadata (project, environment, owner, etc.)
   - Set `requiredResourceAccess` based on template's permission manifest
   - Create a client certificate (not secret) — generate a self-signed cert, store in Key Vault

2. **Create service principal** via `POST /servicePrincipals`:
   - Link to the app registration
   - Set `appRoleAssignmentRequired = true` (no self-service consent)

3. **Grant admin consent** for Graph permissions:
   - `POST /servicePrincipals/{id}/appRoleAssignments` for application permissions
   - Only grant permissions that are in the pre-approved allow-list

4. **Pre-approved Graph permissions allow-list:**

| Permission | Type | Auto-Consent | Notes |
|-----------|------|-------------|-------|
| `User.Read` | Delegated | Yes | Basic user profile |
| `User.ReadBasic.All` | Delegated | Yes | Basic profiles of all users |
| `Sites.Selected` | Application | Yes | Requires separate site grant |
| `openid`, `profile`, `email` | Delegated | Yes | Standard OIDC |
| Custom API permissions | Application | Yes | Between own apps only |
| `Sites.Read.All` | Application | No — Tier 3 | Broad SharePoint read |
| `Sites.ReadWrite.All` | Application | No — Tier 3 | Broad SharePoint write |
| `Mail.Send` | Application | No — Tier 3 | Impersonation risk |
| `Directory.ReadWrite.All` | Application | No — Tier 3 | High privilege |
| `Application.ReadWrite.All` | Application | No — Tier 3 | Can create other apps |

---

### 7.5 Database Schema

> **GitHub Copilot instruction:** Create Entity Framework Core migrations in `src/ProvisioningCopilot.Infrastructure/Data/`

**Tables:**

```sql
-- Core request tracking
CREATE TABLE ProvisioningRequests (
    Id                  UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    ProjectName         NVARCHAR(50) NOT NULL,
    EnvironmentType     NVARCHAR(10) NOT NULL,
    TemplateType        NVARCHAR(100) NOT NULL,
    Status              NVARCHAR(20) NOT NULL,
    ApprovalTier        NVARCHAR(20) NOT NULL,
    RiskLevel           NVARCHAR(10) NOT NULL,
    EstimatedMonthlyCostEur DECIMAL(10,2) NULL,
    RequestedBy         NVARCHAR(256) NOT NULL,  -- UPN
    ApprovedBy          NVARCHAR(256) NULL,
    RejectionReason     NVARCHAR(1000) NULL,
    CreatedAt           DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ApprovedAt          DATETIME2 NULL,
    CompletedAt         DATETIME2 NULL,
    ExpiresAt           DATETIME2 NULL,
    ServiceNowTicketId  NVARCHAR(50) NULL,
    PipelineRunId       INT NULL,
    PipelineRunUrl      NVARCHAR(500) NULL,
    ResourceGroupName   NVARCHAR(90) NULL,
    Region              NVARCHAR(30) NOT NULL DEFAULT 'westeurope',
    
    INDEX IX_Status (Status),
    INDEX IX_RequestedBy (RequestedBy),
    INDEX IX_ExpiresAt (ExpiresAt) WHERE ExpiresAt IS NOT NULL
);

-- Graph permissions requested per provisioning request
CREATE TABLE RequestGraphPermissions (
    Id                  INT IDENTITY PRIMARY KEY,
    RequestId           UNIQUEIDENTIFIER NOT NULL REFERENCES ProvisioningRequests(Id),
    PermissionName      NVARCHAR(100) NOT NULL,
    PermissionType      NVARCHAR(20) NOT NULL,  -- 'Delegated' or 'Application'
    ConsentGranted      BIT NOT NULL DEFAULT 0,
    
    INDEX IX_RequestId (RequestId)
);

-- Resources provisioned for each request
CREATE TABLE ProvisionedResources (
    Id                  INT IDENTITY PRIMARY KEY,
    RequestId           UNIQUEIDENTIFIER NOT NULL REFERENCES ProvisioningRequests(Id),
    ResourceName        NVARCHAR(256) NOT NULL,
    ResourceType        NVARCHAR(100) NOT NULL,
    AzureResourceId     NVARCHAR(500) NULL,
    
    INDEX IX_RequestId (RequestId)
);

-- App registration details
CREATE TABLE AppRegistrations (
    Id                  INT IDENTITY PRIMARY KEY,
    RequestId           UNIQUEIDENTIFIER NOT NULL REFERENCES ProvisioningRequests(Id),
    AppId               NVARCHAR(36) NOT NULL,   -- Application (client) ID
    ObjectId            NVARCHAR(36) NOT NULL,   -- Object ID in Entra
    ServicePrincipalId  NVARCHAR(36) NOT NULL,
    DisplayName         NVARCHAR(256) NOT NULL,
    CertificateKeyVaultSecretName NVARCHAR(256) NULL,
    
    INDEX IX_RequestId (RequestId),
    INDEX IX_AppId (AppId)
);

-- Audit log for all state changes
CREATE TABLE AuditLog (
    Id                  BIGINT IDENTITY PRIMARY KEY,
    RequestId           UNIQUEIDENTIFIER NULL REFERENCES ProvisioningRequests(Id),
    Action              NVARCHAR(50) NOT NULL,
    PerformedBy         NVARCHAR(256) NOT NULL,
    Details             NVARCHAR(MAX) NULL,      -- JSON
    Timestamp           DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    
    INDEX IX_RequestId (RequestId),
    INDEX IX_Timestamp (Timestamp)
);
```

---

## 8. Phase 2 — POC Self-Service (Weeks 5–8)

### Goal

Build the MCP App, AI agent, and approval flow. Start with POC auto-provisioning only (Tier 1). This is the highest-pain-relief, lowest-risk deliverable.

### Deliverables

1. .NET 10 MCP Server with provisioning tools
2. AI classification service (Azure AI Foundry integration)
3. Teams adaptive card approval flow
4. ServiceNow bi-directional sync
5. End-to-end POC fast-track flow

---

### 8.1 .NET 10 MCP Server

> **GitHub Copilot instruction:** This is the main application. Use DDD architecture with the `.slnx` solution format.

#### Solution Structure

```
AzureProvisioningCopilot/
├── AzureProvisioningCopilot.slnx
├── src/
│   ├── ProvisioningCopilot.McpServer/       # MCP Server + API host
│   │   ├── Tools/                           # MCP tool definitions
│   │   │   ├── ProvisionTool.cs
│   │   │   ├── StatusTool.cs
│   │   │   ├── PermissionTool.cs
│   │   │   └── DashboardTool.cs
│   │   ├── Services/                        # MCP-specific orchestration
│   │   │   └── McpToolOrchestrator.cs
│   │   ├── Configuration/
│   │   │   └── McpServerOptions.cs
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs
│   │   └── Program.cs
│   ├── ProvisioningCopilot.Domain/          # Entities, value objects, domain services
│   │   ├── Entities/
│   │   │   └── ProvisioningRequest.cs
│   │   ├── ValueObjects/
│   │   │   ├── ResourceName.cs
│   │   │   ├── CostEstimate.cs
│   │   │   ├── ProjectName.cs
│   │   │   └── TagSet.cs
│   │   ├── Enums/
│   │   │   └── Enums.cs
│   │   ├── Errors/
│   │   │   └── DomainErrors.cs
│   │   └── Interfaces/
│   │       └── Interfaces.cs
│   ├── ProvisioningCopilot.Application/     # Use cases (CQRS handlers)
│   │   ├── Commands/
│   │   │   ├── CreateProvisioningRequestHandler.cs
│   │   │   ├── ApproveRequestHandler.cs
│   │   │   ├── RejectRequestHandler.cs
│   │   │   └── TriggerProvisioningHandler.cs
│   │   ├── Queries/
│   │   │   ├── GetRequestStatusHandler.cs
│   │   │   └── GetUserRequestsHandler.cs
│   │   ├── DTOs/
│   │   │   └── DTOs.cs
│   │   ├── Interfaces/
│   │   │   └── IProvisioningOrchestrator.cs
│   │   └── Validators/
│   │       └── CreateProvisioningRequestValidator.cs
│   └── ProvisioningCopilot.Infrastructure/  # External service integrations
│       ├── AzureDevOps/
│       │   └── AzureDevOpsPipelineService.cs
│       ├── EntraId/
│       │   └── EntraIdService.cs
│       ├── Graph/
│       │   └── GraphPermissionService.cs
│       ├── CostEstimation/
│       │   └── AzureCostEstimationService.cs
│       ├── ServiceNow/
│       │   └── ServiceNowService.cs
│       ├── AiFoundry/
│       │   └── AiClassificationService.cs
│       ├── Teams/
│       │   └── TeamsNotificationService.cs
│       ├── Data/
│       │   ├── AppDbContext.cs
│       │   └── ProvisioningRequestRepository.cs
│       └── Extensions/
│           └── ServiceCollectionExtensions.cs
├── tests/
│   ├── ProvisioningCopilot.Domain.Tests/
│   └── ProvisioningCopilot.Application.Tests/
├── infra/
│   ├── modules/                             # Bicep templates (Phase 1)
│   ├── templates/                           # App registration manifests
│   └── pipelines/                           # Azure DevOps YAML
└── docs/
    └── PRD.md                               # This document
```

#### MCP Server Setup

**File: `src/ProvisioningCopilot.McpServer/ProvisioningCopilot.McpServer.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="ModelContextProtocol.AspNetCore" Version="0.*" />
    <PackageReference Include="Serilog.AspNetCore" Version="9.*" />
    <PackageReference Include="Serilog.Sinks.Console" Version="6.*" />
    <PackageReference Include="Serilog.Sinks.File" Version="6.*" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="7.*" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\ProvisioningCopilot.Application\ProvisioningCopilot.Application.csproj" />
    <ProjectReference Include="..\ProvisioningCopilot.Infrastructure\ProvisioningCopilot.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

**File: `src/ProvisioningCopilot.McpServer/Program.cs`**

```csharp
// Setup:
// 1. Configure Serilog (structured logging)
// 2. Register MCP server with ModelContextProtocol.AspNetCore
// 3. Register application services (DI)
// 4. Register infrastructure services (DI)
// 5. Map MCP SSE endpoint at /mcp (for M365 Copilot)
// 6. Map REST API endpoints (for Teams webhooks, pipeline callbacks)
// 7. Map health check endpoint
// 8. Configure authentication with Entra ID bearer tokens
```

#### MCP Tool Definitions

> **GitHub Copilot instruction:** Each MCP tool is a class annotated with `[McpServerTool]` attributes. The MCP SDK handles serialization and transport.

**File: `src/ProvisioningCopilot.McpServer/Tools/ProvisionTool.cs`**

```csharp
// Tool: provision_environment
// Description: "Request a new Azure environment for your project. Describe what 
//               you need in natural language, or specify the template and environment
//               type directly."
//
// Parameters:
//   - description (string, required): Natural language description OR structured request
//   - projectName (string, optional): Override auto-detected project name
//   - environmentType (string, optional): poc/dev/qa/uat/prod — defaults to poc
//   - region (string, optional): Azure region — defaults to westeurope
//
// Flow:
//   1. Call AI classification service to parse the description
//   2. Create ProvisioningRequest entity (auto-classifies approval tier)
//   3. Estimate cost via Azure pricing API
//   4. Validate against policy (budget ceiling, allowed permissions)
//   5. If Tier 1 (auto-approve): auto-approve and trigger pipeline immediately
//   6. If Tier 2/3: send approval card to Teams, create ServiceNow ticket
//   7. Return ProvisioningPlanDto with all details for the interactive widget
//
// Returns: JSON with requestId, plan details, estimated cost, approval tier,
//          and a list of resources that will be created
```

**File: `src/ProvisioningCopilot.McpServer/Tools/StatusTool.cs`**

```csharp
// Tool: check_status
// Description: "Check the status of a provisioning request."
//
// Parameters:
//   - requestId (string, optional): Specific request ID
//   - showAll (boolean, optional): Show all your requests (default: false)
//
// Returns: Request status, pipeline progress, provisioned resources,
//          and Key Vault URI for retrieving credentials
```

**File: `src/ProvisioningCopilot.McpServer/Tools/PermissionTool.cs`**

```csharp
// Tool: request_permissions
// Description: "Request additional Graph API permissions for an existing 
//               app registration."
//
// Parameters:
//   - appRegistrationName (string, required): Name or ID of the app registration
//   - permissions (string[], required): List of Graph permission names
//   - justification (string, required): Why these permissions are needed
//
// Flow:
//   1. Validate permissions against allow-list
//   2. If all are pre-approved: grant consent automatically
//   3. If any are elevated: route to Tier 3 approval
//   4. Update ServiceNow ticket
```

**File: `src/ProvisioningCopilot.McpServer/Tools/DashboardTool.cs`**

```csharp
// Tool: my_projects
// Description: "View all your provisioned projects, costs, and expiry dates."
//
// Returns: Interactive widget (HTML via MCP Apps) showing:
//   - Active projects with environment badges
//   - Monthly cost per project
//   - POC expiry countdowns
//   - Quick actions: extend POC, request teardown, add permissions
```

---

### 8.2 AI Classification Service

> **GitHub Copilot instruction:** Create `src/ProvisioningCopilot.Infrastructure/AiFoundry/AiClassificationService.cs`

**System prompt for Azure AI Foundry:**

```
You are an Azure infrastructure classification agent. Given a natural language 
description of an infrastructure need, you must output a JSON object with:

{
  "projectName": "kebab-case project name (3-50 chars)",
  "environment": "poc|dev|qa|uat|prod",
  "template": "function-app-storage-kv|api-angular-sql-storage-kv|api-angular-dataverse-sharepoint|api-angular-ai-stack|api-angular-content-understanding",
  "graphPermissions": ["User.Read", "Sites.Selected", ...],
  "summary": "One-line summary of what will be provisioned",
  "confidence": 0.0-1.0
}

Rules:
- If the description mentions "POC", "proof of concept", "experiment", "try out", 
  or "prototype", set environment to "poc".
- If the description mentions "Function App" or "serverless" or "event-driven", 
  use template "function-app-storage-kv".
- If the description mentions "API" with "SQL" or "database", use 
  "api-angular-sql-storage-kv".
- If the description mentions "SharePoint" or "Dataverse" or "Power Platform", 
  use "api-angular-dataverse-sharepoint".
- If the description mentions "AI", "GPT", "LLM", "document intelligence", 
  "AI Search", or "cognitive", use "api-angular-ai-stack".
- If the description mentions "Content Understanding", use 
  "api-angular-content-understanding".
- Always include "User.Read" in graphPermissions.
- If SharePoint is mentioned, include "Sites.Selected".
- If confidence < 0.7, include a "clarificationNeeded" field with a question.

Respond ONLY with valid JSON. No markdown, no explanation.
```

**Implementation notes:**
- Use `HttpClient` to call the Azure AI Foundry endpoint
- Endpoint URL and API key from configuration (`AiFoundry:Endpoint`, `AiFoundry:ApiKey`)
- Model deployment name from configuration (`AiFoundry:ModelDeploymentName`)
- Parse response as JSON, validate all fields, return `Result<ClassificationResult>`
- If confidence < 0.7, return the result with a clarification question — the MCP tool will ask the user

---

### 8.3 Teams Adaptive Card Approval

> **GitHub Copilot instruction:** Create `src/ProvisioningCopilot.Infrastructure/Teams/TeamsNotificationService.cs`

**Adaptive Card JSON template for approval:**

```json
{
  "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
  "type": "AdaptiveCard",
  "version": "1.5",
  "body": [
    {
      "type": "ColumnSet",
      "columns": [
        {
          "type": "Column",
          "width": "auto",
          "items": [{
            "type": "TextBlock",
            "text": "🔧",
            "size": "large"
          }]
        },
        {
          "type": "Column",
          "width": "stretch",
          "items": [
            {
              "type": "TextBlock",
              "text": "Infrastructure Provisioning Request",
              "weight": "bolder",
              "size": "medium"
            },
            {
              "type": "TextBlock",
              "text": "Requested by {{requestedBy}}",
              "isSubtle": true,
              "spacing": "none"
            }
          ]
        }
      ]
    },
    {
      "type": "FactSet",
      "facts": [
        { "title": "Project", "value": "{{projectName}}" },
        { "title": "Environment", "value": "{{environmentType}}" },
        { "title": "Template", "value": "{{templateName}}" },
        { "title": "Approval Tier", "value": "{{approvalTier}}" },
        { "title": "Risk Level", "value": "{{riskLevel}}" },
        { "title": "Est. Monthly Cost", "value": "€{{estimatedCost}}/month" },
        { "title": "Graph Permissions", "value": "{{graphPermissions}}" }
      ]
    },
    {
      "type": "TextBlock",
      "text": "Resources to be created:",
      "weight": "bolder",
      "spacing": "medium"
    },
    {
      "type": "TextBlock",
      "text": "{{resourceList}}",
      "wrap": true,
      "isSubtle": true
    }
  ],
  "actions": [
    {
      "type": "Action.Submit",
      "title": "✅ Approve",
      "style": "positive",
      "data": {
        "action": "approve",
        "requestId": "{{requestId}}"
      }
    },
    {
      "type": "Action.ShowCard",
      "title": "❌ Reject",
      "card": {
        "type": "AdaptiveCard",
        "body": [{
          "type": "Input.Text",
          "id": "rejectionReason",
          "placeholder": "Reason for rejection...",
          "isMultiline": true,
          "isRequired": true
        }],
        "actions": [{
          "type": "Action.Submit",
          "title": "Confirm Rejection",
          "style": "destructive",
          "data": {
            "action": "reject",
            "requestId": "{{requestId}}"
          }
        }]
      }
    }
  ]
}
```

**Webhook endpoint:** The MCP Server exposes `POST /api/approvals/callback` to receive approval/rejection from Teams. This endpoint:
1. Validates the incoming webhook signature
2. Extracts `requestId`, `action`, and `approverUpn`
3. Calls `ApproveRequestHandler` or `RejectRequestHandler`
4. If approved: triggers provisioning pipeline
5. Updates ServiceNow ticket

---

### 8.4 ServiceNow Integration

> **GitHub Copilot instruction:** Create `src/ProvisioningCopilot.Infrastructure/ServiceNow/ServiceNowService.cs`

**ServiceNow API calls:**

| Action | API | When |
|--------|-----|------|
| Create ticket | `POST /api/now/table/sc_request` | On request creation |
| Update status | `PATCH /api/now/table/sc_request/{id}` | On every status change |
| Add work note | `POST /api/now/table/sc_request/{id}` | On approval, completion, failure |

**Ticket fields mapping:**

```json
{
  "short_description": "Azure Provisioning: {projectName} ({environment})",
  "description": "Template: {template}\nRisk: {riskLevel}\nEst. Cost: €{cost}/mo\nGraph Permissions: {permissions}\n\nAuto-created by Provisioning Copilot",
  "assignment_group": "Infrastructure Team",
  "category": "Cloud Infrastructure",
  "priority": 4,
  "u_custom_fields": {
    "u_request_id": "{requestId}",
    "u_approval_tier": "{approvalTier}",
    "u_environment_type": "{environment}"
  }
}
```

---

### 8.5 End-to-End POC Fast-Track Flow

> This is the critical happy path that must work end-to-end by the end of Phase 2.

```
Step 1: Developer opens Copilot Chat, types:
        "I need a Function App for a POC to test event processing 
         with Azure Storage queues. Project name: event-processor"

Step 2: MCP Server receives the message via provision_environment tool
        → AI Foundry classifies: POC, function-app-storage-kv template
        → Creates ProvisioningRequest entity
        → Auto-classifies as Tier 1 (POC + standard template + no elevated perms)

Step 3: Cost estimation returns €12.50/month (well under €200 ceiling)
        → SetCostEstimate succeeds
        → Status moves to PendingApproval

Step 4: Since Tier 1, AutoApprove() is called immediately
        → Status moves to Approved
        → ServiceNow ticket created automatically
        → Audit log entry written

Step 5: Pipeline triggered via Azure DevOps REST API
        → Parameters: template=function-app-storage-kv, project=event-processor, env=poc
        → Status moves to Provisioning

Step 6: Pipeline executes:
        → Creates RG: ctn-event-processor-poc-rg-weu-001
        → Deploys Bicep module from ACR registry
        → Creates app registration: ctn-event-processor-poc-appreg-api
        → Creates service principal
        → Grants User.Read consent
        → Stores credentials in Key Vault: ctn-event-processor-poc-kv-weu-001
        → Sends completion callback to MCP Server

Step 7: MCP Server receives callback
        → Status moves to Completed
        → ServiceNow ticket updated to Resolved
        → Audit log entry written

Step 8: Developer sees in Copilot Chat:
        "✅ Your POC environment is ready!
         
         Resource Group: ctn-event-processor-poc-rg-weu-001
         Function App: ctn-event-processor-poc-func-weu-001
         Storage: ctneventprocessorpocstweu001
         Key Vault: ctn-event-processor-poc-kv-weu-001
         App Insights: ctn-event-processor-poc-appi-weu-001
         
         Credentials are in Key Vault. Your service principal has access.
         This POC expires on 2026-05-15. You'll get a reminder at 7 days."

Total elapsed time: ~8-12 minutes
```

---

## 9. Phase 3 — Full Lifecycle (Weeks 9–12)

### Goal

Extend to all environments (dev/QA/UAT/prod), add permission management for existing app registrations, implement cost governance and POC auto-expiry, and clean up the existing 100+ app registrations.

### Deliverables

1. Tier 2 and Tier 3 approval flows
2. Permission management tool (for Graph API requests on existing apps)
3. POC expiry engine (Azure Function on timer trigger)
4. Cost governance alerts
5. App registration cleanup report and execution

---

### 9.1 Tier 2 & Tier 3 Approval Flows

**Tier 2 (Single Approval):**
- Trigger: Dev/QA/UAT requests with standard templates
- Approval routing: Send adaptive card to the `Infra-Approvers` Teams channel
- SLA: 4 hours. After 4 hours, send a reminder. After 8 hours, escalate to manager.
- On approval: trigger pipeline automatically

**Tier 3 (Multi-Approval):**
- Trigger: Production requests OR elevated Graph permissions
- Approval routing: Send adaptive card to BOTH `Infra-Approvers` AND `Security-Approvers` channels
- Requires approval from at least one member of EACH group
- SLA: 2 business days. After 1 day, send reminder. After 2 days, escalate.
- On approval: trigger pipeline automatically

> **GitHub Copilot instruction:** Extend the `ApproveRequestHandler` to track partial approvals for Tier 3. Add an `Approvals` table:

```sql
CREATE TABLE Approvals (
    Id          INT IDENTITY PRIMARY KEY,
    RequestId   UNIQUEIDENTIFIER NOT NULL REFERENCES ProvisioningRequests(Id),
    ApproverUpn NVARCHAR(256) NOT NULL,
    ApproverGroup NVARCHAR(50) NOT NULL,  -- 'infra' or 'security'
    Decision    NVARCHAR(10) NOT NULL,    -- 'approved' or 'rejected'
    Reason      NVARCHAR(1000) NULL,
    DecidedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    
    INDEX IX_RequestId (RequestId)
);
```

---

### 9.2 Permission Management Tool

> **GitHub Copilot instruction:** This is the `request_permissions` MCP tool defined in section 8.1.

Additional implementation detail for Phase 3:

- Query existing app registrations via Microsoft Graph: `GET /applications?$filter=startswith(displayName, '{companyPrefix}-')`
- Present a searchable list to the user in the MCP App widget
- Allow adding permissions to any app registration the user owns (based on `notes` metadata)
- Validate against the allow-list before proceeding
- For `Sites.Selected`: after consent grant, prompt user for which SharePoint site(s) to grant access to, then call `POST /sites/{siteId}/permissions` with the app's service principal

---

### 9.3 POC Expiry Engine

> **GitHub Copilot instruction:** Create an Azure Function project `ProvisioningCopilot.ExpiryFunction` with a timer trigger.

**Timer trigger:** Runs daily at 06:00 UTC.

**Logic:**

```
1. Query all ProvisioningRequests WHERE Status = 'Completed' AND ExpiresAt IS NOT NULL

2. For requests expiring in 7 days:
   → Send reminder via Teams to the owner
   → Include "Extend 30 days" and "Teardown now" action buttons

3. For requests expiring in 1 day:
   → Send urgent reminder via Teams AND email (Outlook)

4. For requests past expiry:
   → Deallocate (stop) all compute resources in the resource group
   → Do NOT delete yet — mark as "Expired"
   → Send notification: "Your POC has been stopped. Resources will be deleted in 7 days."
   → Update ServiceNow ticket

5. For requests expired + 7 days (grace period):
   → Delete the resource group
   → Delete the app registration
   → Delete the service principal
   → Mark request as "Cleaned up"
   → Update ServiceNow ticket to Closed
```

**Extension flow:** When user clicks "Extend 30 days" in the Teams card:
- Callback to MCP Server: `POST /api/poc/extend`
- Validate: max 2 extensions (total 90 days)
- Update `ExpiresAt` on the request
- Update ServiceNow ticket

---

### 9.4 App Registration Cleanup

> **GitHub Copilot instruction:** Create a one-time migration script and a recurring audit report.

**Step 1: Inventory scan**
- Query ALL app registrations via Graph: `GET /applications?$top=999`
- For each, extract: displayName, createdDateTime, notes, owners, assignedPermissions
- Classify: does it match the naming convention? Does it have required metadata?
- Output: CSV report with columns: Name, Created, HasOwner, MatchesConvention, Permissions, Recommendation

**Step 2: Classification rules**
- If created by Provisioning Copilot (notes contain `"createdBy": "provisioning-copilot"`): skip (already governed)
- If matches `{company}-{project}-{env}-appreg-*` pattern: classify as "governed"
- If has no owners and no sign-in activity in 90 days: classify as "candidate for deletion"
- If has owners but no convention: classify as "needs remediation"

**Step 3: Remediation actions (manual approval required for each batch)**
- Add missing metadata to notes field
- Rename to match convention (where possible without breaking clients)
- Flag orphaned registrations for infra team review

---

## 10. Phase 4 — Optimization (Ongoing)

### 10.1 Compliance Dashboard

- Power BI report embedded in the MCP App widget
- Metrics: requests by status, average approval time, cost by project/environment, compliance score, app registration health

### 10.2 Template Catalog Expansion

- Allow infra team to submit new templates via a PR to the Bicep module registry
- AI agent learns to recommend new templates based on request patterns
- Community templates: teams can share reusable patterns

### 10.3 PIM/JIT Access for DevOps

- Explore extending Privileged Identity Management to the DevOps team
- Time-limited Contributor access on specific resource groups
- Triggered by the provisioning copilot as part of the approval flow

### 10.4 Feedback Loop

- After each provisioning, send a satisfaction survey (1-5 stars) via Teams
- Track: time to first resource, number of follow-ups, template accuracy
- Use feedback to improve AI classification prompts

---

## 11. Security & Compliance

### ISO 27001 Controls

| Control | Implementation |
|---------|---------------|
| A.5.1 — Information security policies | Policy-as-code in Bicep templates; Azure Policy assignments |
| A.8.1 — Asset inventory | Auto-tagged resources, app registration metadata, audit log |
| A.8.2 — Classification | Environment-based classification (POC/dev/QA/UAT/prod) |
| A.9.1 — Access control | RBAC with least-privilege; managed identities; no shared secrets |
| A.9.4 — System access control | Entra ID auth on all endpoints; bearer token validation |
| A.12.4 — Logging and monitoring | All actions logged to audit table + Azure Monitor |
| A.14.2 — Secure development | IaC from pre-approved templates only; no manual portal changes |

### GDPR Controls

| Requirement | Implementation |
|-------------|---------------|
| Data residency | All resources deployed to `westeurope` by default; enforced by Bicep |
| Data encryption | Storage: SSE with Microsoft-managed keys; SQL: TDE; KV: HSM-backed for prod |
| Access logging | All Key Vault access logged; all admin actions in audit table |
| Right to erasure | App registration metadata can be purged via cleanup scripts |

### Authentication & Authorization

| Component | Auth Method |
|-----------|-------------|
| MCP Server → M365 Copilot | Entra ID SSO (OAuth 2.1) |
| MCP Server → Azure DevOps | Service principal with PAT |
| MCP Server → Microsoft Graph | Managed identity with app permissions |
| MCP Server → Azure AI Foundry | API key (stored in Key Vault) |
| MCP Server → ServiceNow | OAuth 2.0 client credentials |
| Pipeline → Azure | Service principal (Contributor + UAA) |
| Pipeline → Graph | Same SP with Application.ReadWrite.All |

---

## 12. Cost Governance

### Budget Ceilings

| Environment | Monthly Ceiling (EUR) | Alert Thresholds |
|-------------|----------------------|-----------------|
| POC | €200 | 50%, 80%, 100% |
| Dev | €500 | 50%, 80%, 100% |
| QA | €500 | 50%, 80%, 100% |
| UAT | €1,000 | 50%, 80%, 100% |
| Prod | €5,000 (default, adjustable) | 50%, 80%, 90%, 100% |

### Cost Estimation per Template

| Template | POC Est. | Dev/QA Est. | Prod Est. |
|----------|----------|-------------|-----------|
| Function App + Storage + KV | €12-25/mo | €80-150/mo | €200-500/mo |
| API + Angular + SQL + Storage + KV | €30-60/mo | €150-300/mo | €500-1500/mo |
| API + Angular + Dataverse + SP | €20-40/mo | €100-200/mo | €300-800/mo |
| API + Angular + AI Stack | €50-100/mo | €200-500/mo | €800-3000/mo |
| API + Angular + Content Understanding | €40-80/mo | €150-400/mo | €600-2000/mo |

*Estimates based on minimum SKUs. Actual cost depends on usage.*

### Auto-configured Cost Alerts

When a resource group is provisioned, the pipeline automatically creates:
1. Azure Cost Management budget for the resource group
2. Action group that sends alerts to the project owner
3. Action group that sends alerts to the FinOps Teams channel at 80% and 100%

---

## 13. Observability

### Logging Strategy

| Log Source | Destination | Retention |
|-----------|-------------|-----------|
| MCP Server (Serilog) | Application Insights + Log Analytics | 90 days |
| Azure DevOps Pipeline | Azure DevOps built-in | 365 days |
| Provisioning audit trail | Azure SQL (AuditLog table) | 7 years (ISO 27001) |
| Resource diagnostic logs | Central Log Analytics workspace | 90 days |
| Cost alerts | Azure Monitor → Teams channel | N/A (real-time) |

### Key Metrics (Application Insights)

| Metric | Target | Alert Threshold |
|--------|--------|----------------|
| Request-to-completion time (Tier 1) | < 15 min | > 30 min |
| Request-to-completion time (Tier 2) | < 4 hours | > 8 hours |
| Request-to-completion time (Tier 3) | < 2 days | > 3 days |
| Pipeline success rate | > 95% | < 90% |
| AI classification confidence | > 0.8 avg | < 0.7 avg |
| ServiceNow sync failures | 0 | > 0 |

### Health Checks

The MCP Server exposes `/health` and `/health/ready` endpoints:
- `/health`: Basic liveness (is the process running?)
- `/health/ready`: Deep readiness (can connect to SQL, Graph, Azure DevOps, ServiceNow, AI Foundry?)

---

## 14. Appendix

### A. Configuration (appsettings.json structure)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=tcp:...;Database=ProvisioningCopilot;..."
  },
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "{tenant-id}",
    "ClientId": "{client-id}"
  },
  "AiFoundry": {
    "Endpoint": "https://{resource}.openai.azure.com/",
    "ApiKey": "@Microsoft.KeyVault(SecretUri=...)",
    "ModelDeploymentName": "gpt-4o",
    "ApiVersion": "2024-12-01-preview"
  },
  "AzureDevOps": {
    "OrganizationUrl": "https://dev.azure.com/{org}",
    "ProjectName": "{project}",
    "PipelineId": 123,
    "PatSecretName": "azure-devops-pat"
  },
  "ServiceNow": {
    "InstanceUrl": "https://{instance}.service-now.com",
    "ClientId": "{client-id}",
    "ClientSecretName": "servicenow-client-secret"
  },
  "Teams": {
    "WebhookUrl": "@Microsoft.KeyVault(SecretUri=...)",
    "InfraApproversChannelId": "{channel-id}",
    "SecurityApproversChannelId": "{channel-id}"
  },
  "Provisioning": {
    "CompanyPrefix": "ctn",
    "DefaultRegion": "westeurope",
    "DefaultSubscriptionId": "{subscription-id}",
    "BicepRegistryUrl": "ctnbicepregistry.azurecr.io",
    "PocMaxDays": 30,
    "PocMaxExtensions": 2,
    "CallbackBaseUrl": "https://{mcp-server-url}/api/callbacks"
  },
  "BudgetCeilings": {
    "Poc": 200,
    "Dev": 500,
    "Qa": 500,
    "Uat": 1000,
    "Prod": 5000
  }
}
```

### B. Graph Permission IDs (Quick Reference)

| Permission | ID | Type |
|-----------|-----|------|
| User.Read | `e1fe6dd8-ba31-4d61-89e7-88639da4683d` | Delegated |
| User.ReadBasic.All | `b340eb25-3456-403f-be2f-af7a0d370277` | Delegated |
| Sites.Selected | `883ea226-0bf2-4a8f-9f9d-92c9162a727d` | Application |
| openid | `37f7f235-527c-4136-accd-4a02d197296e` | Delegated |
| profile | `14dad69e-099b-42c9-810b-d002981feec1` | Delegated |
| email | `64a6cdd6-aab1-4aaf-94b8-3cc8405e90d0` | Delegated |

### C. Azure DevOps REST API — Trigger Pipeline

```http
POST https://dev.azure.com/{org}/{project}/_apis/pipelines/{pipelineId}/runs?api-version=7.1
Content-Type: application/json
Authorization: Bearer {PAT}

{
  "templateParameters": {
    "templateName": "function-app-storage-kv",
    "projectName": "event-processor",
    "environmentType": "poc",
    "location": "westeurope",
    "companyPrefix": "ctn",
    "ownerObjectId": "guid",
    "servicePrincipalObjectId": "guid",
    "requestId": "guid",
    "tags": "{\"project\":\"event-processor\",\"environment\":\"poc\",...}"
  }
}
```

### D. MCP Server Registration in M365

To register the MCP App in M365 Copilot:

1. Use Microsoft 365 Agents Toolkit for VS Code
2. Select "Add an Action" → "Start with an MCP Server"
3. Provide the MCP Server SSE URL: `https://{mcp-server-url}/mcp`
4. Configure authentication: Entra ID SSO
5. Publish to the organization's M365 Agent Store via Admin Center
6. IT admin approves and scopes to dev/DevOps teams

### E. Risk Scoring Matrix

| Factor | Low (0 pts) | Medium (1 pt) | High (2 pts) | Critical (3 pts) |
|--------|-------------|---------------|--------------|-------------------|
| Environment | POC | Dev/QA | UAT | Prod |
| Graph Permissions | User.Read only | Sites.Selected | Sites.Read.All | Directory.ReadWrite.All |
| Estimated Cost | < €50/mo | €50-200/mo | €200-1000/mo | > €1000/mo |
| External Access | None | Internal API | Partner API | Public-facing |

**Tier assignment:**
- 0-1 points: Tier 1 (Auto-approve)
- 2-3 points: Tier 2 (Single approval)
- 4+ points: Tier 3 (Multi-approval)

---

*End of document. This PRD should be placed at the root of the repository as `docs/PRD.md` and referenced by GitHub Copilot for implementation guidance.*
