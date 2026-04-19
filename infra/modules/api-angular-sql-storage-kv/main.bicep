// Template 2: .NET API + Angular + SQL + Storage + Key Vault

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
param sqlAdminGroupObjectId string
@description('AAD group display name for SQL admin')
param sqlAdminGroupDisplayName string
param sqlDatabaseSku string = 'Basic'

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
var sqlServerName = '${rawBase}-sql-${regionAbbr}-${instance}'
var sqlDbName = '${rawBase}-sqldb-${regionAbbr}-${instance}'

var kvSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'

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

module plan 'plan.bicep' = {
  name: 'plan'
  params: { name: planName, location: location, tags: allTags, sku: isProd ? 'P1v3' : 'B1' }
}

module apiApp 'web-app.bicep' = {
  name: 'apiApp'
  params: { name: apiAppName, location: location, tags: allTags, planId: plan.outputs.planId, linuxFxVersion: 'DOTNETCORE|10.0', appInsightsConnectionString: appInsights.outputs.connectionString, workspaceId: law.outputs.workspaceId }
}

module webApp 'web-app.bicep' = {
  name: 'webApp'
  params: { name: webAppName, location: location, tags: allTags, planId: plan.outputs.planId, linuxFxVersion: 'NODE|20-lts', appInsightsConnectionString: appInsights.outputs.connectionString, workspaceId: law.outputs.workspaceId }
}

module sql 'sql.bicep' = {
  name: 'sql'
  params: {
    serverName: sqlServerName
    databaseName: sqlDbName
    location: location
    tags: allTags
    adminGroupObjectId: sqlAdminGroupObjectId
    adminGroupDisplayName: sqlAdminGroupDisplayName
    skuName: sqlDatabaseSku
    workspaceId: law.outputs.workspaceId
  }
}

module rbacKvApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-kv-api'
  params: { scopeResourceId: keyVault.outputs.keyVaultId, principalId: apiApp.outputs.principalId, roleDefinitionId: kvSecretsUserRoleId }
}

module rbacKvSp '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-kv-sp'
  params: { scopeResourceId: keyVault.outputs.keyVaultId, principalId: servicePrincipalObjectId, roleDefinitionId: kvSecretsUserRoleId }
}

module rbacStApi '../function-app-storage-kv/role-assignment.bicep' = {
  name: 'rbac-st-api'
  params: { scopeResourceId: storage.outputs.storageAccountId, principalId: apiApp.outputs.principalId, roleDefinitionId: storageBlobDataContributorRoleId }
}

output apiAppName string = apiApp.outputs.name
output webAppName string = webApp.outputs.name
output sqlServerName string = sql.outputs.serverName
output sqlDatabaseName string = sql.outputs.databaseName
output storageAccountName string = storage.outputs.storageAccountName
output keyVaultUri string = keyVault.outputs.keyVaultUri
output apiManagedIdentityPrincipalId string = apiApp.outputs.principalId
