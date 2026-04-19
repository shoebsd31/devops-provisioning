param name string
param location string
param tags object
param sku object

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: sku.name
    tier: sku.tier
  }
  kind: 'functionapp'
  properties: {
    reserved: true
  }
}

output planId string = plan.id
output planName string = plan.name
