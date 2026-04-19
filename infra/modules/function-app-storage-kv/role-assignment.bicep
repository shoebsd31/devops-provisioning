// Resource-group-scoped role assignment. For POC and non-prod workloads,
// assigning at RG scope is acceptable and keeps modules simple.
@description('Unused in RG-scope assignment; kept for symmetry across module calls.')
param scopeResourceId string = ''
param principalId string
param roleDefinitionId string
param principalType string = 'ServicePrincipal'
@description('Not used in this module; retained to keep the interface stable.')
param scope string = 'resourceGroup'

var roleDefId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roleDefinitionId)
var assignmentName = guid(resourceGroup().id, principalId, roleDefinitionId, scopeResourceId)

resource ra 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: assignmentName
  properties: {
    principalId: principalId
    roleDefinitionId: roleDefId
    principalType: principalType
  }
}

output roleAssignmentId string = ra.id
