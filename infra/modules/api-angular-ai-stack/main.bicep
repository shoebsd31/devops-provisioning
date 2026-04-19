// Template 4: .NET API + Angular + AI Foundry + AI Search + Document Intelligence

targetScope = 'resourceGroup'

@minLength(3)
@maxLength(20)
param projectName string
@allowed(['poc', 'dev', 'qa', 'uat', 'prod'])
param environmentType string
param location string
@minLength(2)
@maxLength(5)
param companyPrefix string
param instance string = '001'
param tags object
param ownerObjectId string
param servicePrincipalObjectId string
param aiFoundryEndpoint string
param aiFoundryModelDeploymentName string
param aiSearchSku string = 'basic'

var systemTags = { createdBy: 'provisioning-copilot', managedBy: 'bicep' }
var allTags = union(tags, systemTags)

var rawBase = '${companyPrefix}-${projectName}-${environmentType}'
var regionAbbr = 'weu'
var isProd = environmentType == 'prod'

var storageAccountName = toLower(take(replace('${companyPrefix}${projectName}${environmentType}st${regionAbbr}${instance}', '-', ''), 24))
var keyVaultName = take('${rawBase}-kv-${regionAbbr}-${instance}', 24)
var apiAppName = '${rawBase}-app-${regionAbbr}-${instance}-api'
var webAppName = '${rawBase}-app-${regionAbbr}-${instance}-web'
var planName = '${rawBase}-plan-${regionAbbr}-${instance}'
var appInsightsName = '${rawBase}-appi-${regionAbbr}-${instance}'
var lawName = '${rawBase}-law-${regionAbbr}-${instance}'
var searchName = '${rawBase}-srch-${regionAbbr}-${instance}'
var docIntelName = '${rawBase}-di-${regionAbbr}-${instance}'

var kvSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
var cogServicesOpenAIUserRoleId = '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
var searchIndexDataContributorRoleId = '8ebe5a00-799e-43f5-93ac-243d3dce84a7'
var cogServicesUserRoleId = 'a97b65f3-24c7-4388-baec-2e87135dc908'

module law '../function-app-storage-kv/log-analytics.bicep' = {
  name: 'law'
  params: { name: lawName, location: location, tags: allTags }
}

module appInsights '../function-app-storage-kv/app-insights.bicep' = {
  name: 'appi'
  params: { name: appInsightsName, location: location, tags: allTags, workspaceId: law.outputs.workspaceId }
}

module storage '../function-app-storage-kv/storage.bicep' = {
  name: 'storage'
  params: { name: storageAccountName, location: location, tags: allTags, sku: isProd ? 'Standard_ZRS' : 'Standard_LRS' }
}

module keyVault '../function-app-storage-kv/key-vault.bicep' = {
  name: 'kv'
  params: { name: keyVaultName, location: location, tags: allTags, sku: isProd ? 'premium' : 'standard', enablePurgeProtection: isProd, workspaceId: law.outputs.workspaceId }
}

module plan '../api-angular-sql-storage-kv/plan.bicep' = {
  name: 'plan'
  params: { name: planName, location: location, tags: allTags, sku: isProd ? 'P1v3' : 'B1' }
}

module apiApp '../api-angular-sql-storage-kv/web-app.bicep' = {
  name: 'apiApp'
  params: { name: apiAppName, location: location, tags: allTags, planId: plan.outputs.planId, linuxFxVersion: 'DOTNETCORE|10.0', appInsightsConnectionString: appInsights.outputs.connectionString, workspaceId: law.outputs.workspaceId }
}

module webApp '../api-angular-sql-storage-kv/web-app.bicep' = {
  name: 'webApp'
  params: { name: webAppName, location: location, tags: allTags, planId: plan.outputs.planId, linuxFxVersion: 'NODE|20-lts', appInsightsConnectionString: appInsights.outputs.connectionString, workspaceId: law.outputs.workspaceId }
}

module search 'ai-search.bicep' = {
  name: 'search'
  params: { name: searchName, location: location, tags: allTags, sku: aiSearchSku }
}

module docIntel 'document-intelligence.bicep' = {
  name: 'docIntel'
  params: { name: docIntelName, location: location, tags: allTags }
}

module rbacKvApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-kv-api'
  params: { scopeResourceId: keyVault.outputs.keyVaultId, principalId: apiApp.outputs.principalId, roleDefinitionId: kvSecretsUserRoleId }
}

module rbacStApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-st-api'
  params: { scopeResourceId: storage.outputs.storageAccountId, principalId: apiApp.outputs.principalId, roleDefinitionId: storageBlobDataContributorRoleId }
}

module rbacSearchApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-search-api'
  params: { scopeResourceId: search.outputs.searchId, principalId: apiApp.outputs.principalId, roleDefinitionId: searchIndexDataContributorRoleId }
}

module rbacDiApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-di-api'
  params: { scopeResourceId: docIntel.outputs.accountId, principalId: apiApp.outputs.principalId, roleDefinitionId: cogServicesUserRoleId }
}

module rbacFoundryApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-foundry-api'
  params: { scopeResourceId: resourceGroup().id, principalId: apiApp.outputs.principalId, roleDefinitionId: cogServicesOpenAIUserRoleId }
}

output apiAppName string = apiApp.outputs.name
output webAppName string = webApp.outputs.name
output keyVaultUri string = keyVault.outputs.keyVaultUri
output searchName string = search.outputs.searchName
output docIntelEndpoint string = docIntel.outputs.endpoint
output aiFoundryEndpointOut string = aiFoundryEndpoint
output aiFoundryModelDeploymentNameOut string = aiFoundryModelDeploymentName
output apiManagedIdentityPrincipalId string = apiApp.outputs.principalId
