// Template 1: Function App + Storage + Key Vault (POC Fast-Track)
// Provisions storage, consumption/EP plan, function app, key vault, app insights, law.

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

var systemTags = { createdBy: 'provisioning-copilot', managedBy: 'bicep' }
var allTags = union(tags, systemTags)

var rawBase = '${companyPrefix}-${projectName}-${environmentType}'
var regionAbbr = 'weu'

var isPoc = environmentType == 'poc'
var isProd = environmentType == 'prod'

var storageAccountName = toLower(take(replace('${companyPrefix}${projectName}${environmentType}st${regionAbbr}${instance}', '-', ''), 24))
var keyVaultName = take('${rawBase}-kv-${regionAbbr}-${instance}', 24)
var functionAppName = '${rawBase}-func-${regionAbbr}-${instance}'
var planName = '${rawBase}-plan-${regionAbbr}-${instance}'
var appInsightsName = '${rawBase}-appi-${regionAbbr}-${instance}'
var lawName = '${rawBase}-law-${regionAbbr}-${instance}'

var planSku = isPoc ? { name: 'Y1', tier: 'Dynamic' } : (isProd ? { name: 'EP2', tier: 'ElasticPremium' } : { name: 'EP1', tier: 'ElasticPremium' })
var storageSku = isProd ? 'Standard_ZRS' : 'Standard_LRS'
var kvSku = isProd ? 'premium' : 'standard'

var kvSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
var readerRoleId = 'acdd72a7-3385-48ef-bd42-f606fba81ae7'

module storage 'storage.bicep' = {
  name: 'storage'
  params: {
    name: storageAccountName
    location: location
    tags: allTags
    sku: storageSku
  }
}

module law 'log-analytics.bicep' = {
  name: 'law'
  params: {
    name: lawName
    location: location
    tags: allTags
  }
}

module appInsights 'app-insights.bicep' = {
  name: 'appi'
  params: {
    name: appInsightsName
    location: location
    tags: allTags
    workspaceId: law.outputs.workspaceId
  }
}

module plan 'app-plan.bicep' = {
  name: 'plan'
  params: {
    name: planName
    location: location
    tags: allTags
    sku: planSku
  }
}

module keyVault 'key-vault.bicep' = {
  name: 'kv'
  params: {
    name: keyVaultName
    location: location
    tags: allTags
    sku: kvSku
    enablePurgeProtection: isProd
    workspaceId: law.outputs.workspaceId
  }
}

module functionApp 'function-app.bicep' = {
  name: 'func'
  params: {
    name: functionAppName
    location: location
    tags: allTags
    planId: plan.outputs.planId
    storageAccountName: storage.outputs.storageAccountName
    appInsightsConnectionString: appInsights.outputs.connectionString
    workspaceId: law.outputs.workspaceId
  }
}

module rbacKvFunction 'role-assignment.bicep' = {
  name: 'rbac-kv-func'
  params: {
    scopeResourceId: keyVault.outputs.keyVaultId
    principalId: functionApp.outputs.principalId
    roleDefinitionId: kvSecretsUserRoleId
    principalType: 'ServicePrincipal'
  }
}

module rbacKvSp 'role-assignment.bicep' = {
  name: 'rbac-kv-sp'
  params: {
    scopeResourceId: keyVault.outputs.keyVaultId
    principalId: servicePrincipalObjectId
    roleDefinitionId: kvSecretsUserRoleId
    principalType: 'ServicePrincipal'
  }
}

module rbacStorageFunction 'role-assignment.bicep' = {
  name: 'rbac-st-func'
  params: {
    scopeResourceId: storage.outputs.storageAccountId
    principalId: functionApp.outputs.principalId
    roleDefinitionId: storageBlobDataContributorRoleId
    principalType: 'ServicePrincipal'
  }
}

module rbacReaderOwner 'role-assignment.bicep' = {
  name: 'rbac-reader-owner'
  params: {
    scopeResourceId: subscription().id
    principalId: ownerObjectId
    roleDefinitionId: readerRoleId
    principalType: 'User'
    scope: 'resourceGroup'
  }
}

output resourceGroupName string = resourceGroup().name
output functionAppName string = functionApp.outputs.name
output storageAccountName string = storage.outputs.storageAccountName
output keyVaultName string = keyVault.outputs.keyVaultName
output keyVaultUri string = keyVault.outputs.keyVaultUri
output appInsightsInstrumentationKey string = appInsights.outputs.instrumentationKey
output appInsightsConnectionString string = appInsights.outputs.connectionString
output functionAppManagedIdentityPrincipalId string = functionApp.outputs.principalId
