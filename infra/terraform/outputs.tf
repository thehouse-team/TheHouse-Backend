output "resource_group_name" {
  description = "Azure resource group."
  value       = azurerm_resource_group.this.name
}

output "container_app_environment_name" {
  description = "Container Apps environment."
  value       = var.existing_environment_id == null ? one(azurerm_container_app_environment.this[*].name) : element(split("/", var.existing_environment_id), length(split("/", var.existing_environment_id)) - 1)
}

output "container_app_name" {
  description = "Container App name."
  value       = azurerm_container_app.this.name
}

output "container_app_fqdn" {
  description = "Latest Container App revision FQDN."
  value       = azurerm_container_app.this.latest_revision_fqdn
}

output "container_app_url" {
  description = "Public HTTPS endpoint."
  value       = "https://${azurerm_container_app.this.ingress[0].fqdn}"
}

output "image" {
  description = "Immutable image deployed by Terraform."
  value       = var.image
}

output "min_replicas" {
  value = var.min_replicas
}

output "max_replicas" {
  value = var.max_replicas
}

output "estimated_max_free_window_hours" {
  description = "Theoretical maximum at two 0.25 vCPU / 0.5Gi replicas if the monthly Container Apps free grant is entirely unused."
  value       = 100
}

output "log_analytics_workspace_name" {
  description = "Log Analytics workspace receiving Container Apps logs."
  value       = azurerm_log_analytics_workspace.this.name
}

# NV-09 T03: valores no sensibles para las variables del Environment
# `production` de GitHub (AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_SUBSCRIPTION_ID).
output "cd_azure_client_id" {
  description = "Client ID of the CD managed identity (not a secret)."
  value       = one(azurerm_user_assigned_identity.cd[*].client_id)
}

output "cd_azure_tenant_id" {
  description = "Tenant ID for azure/login (not a secret)."
  value       = data.azurerm_client_config.current.tenant_id
}

output "cd_azure_subscription_id" {
  description = "Subscription ID for azure/login (not a secret)."
  value       = data.azurerm_client_config.current.subscription_id
}

output "content_safety_endpoint" {
  description = "NV-21 1.2.0: set as ContentSafety__Endpoint in the Container App (not a secret)."
  value       = one(azurerm_cognitive_account.content_safety[*].endpoint)
}

output "content_safety_identity_client_id" {
  description = "NV-21 1.2.0: set as ContentSafety__IdentityClientId in the Container App (not a secret)."
  value       = azurerm_user_assigned_identity.app.client_id
}

output "application_insights_name" {
  description = "NV-03 1.3.0-u2: its connection string goes to Observability__AzureMonitorConnectionString (identifies the resource; local auth is disabled)."
  value       = azurerm_application_insights.this.name
}

output "key_vault_uri" {
  description = "NV-27: Key Vault URI for the `keyvaultref:` secret references."
  value       = var.key_vault_enabled ? azurerm_key_vault.app[0].vault_uri : null
}

output "security_monitor_client_id" {
  description = "NV-27: client id for the AZURE_MONITOR_CLIENT_ID repository variable."
  value       = var.security_monitor_enabled ? azurerm_user_assigned_identity.security_monitor[0].client_id : null
}
