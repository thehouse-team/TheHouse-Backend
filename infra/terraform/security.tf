# NV-27 R03: bóveda de secretos. La Container App lee los secretos por
# referencia (`keyvaultref:`) con su identidad administrada; los valores los
# carga el operador con `az keyvault secret set` y nunca pasan por el
# repositorio, por Terraform ni por su estado.
# Red pública con RBAC: Container Apps (plan de consumo) no tiene IP fija ni
# es un servicio de confianza de Azure, y el endpoint privado cuesta ~$7
# USD/mes (NV-27 §5). El acceso exige identidad de Entra ID con rol.
#trivy:ignore:AVD-AZU-0013
resource "azurerm_key_vault" "app" {
  count = var.key_vault_enabled ? 1 : 0

  name                          = var.key_vault_name
  location                      = azurerm_resource_group.this.location
  resource_group_name           = azurerm_resource_group.this.name
  tenant_id                     = data.azurerm_client_config.current.tenant_id
  sku_name                      = "standard"
  rbac_authorization_enabled    = true
  soft_delete_retention_days    = 7
  purge_protection_enabled      = true
  public_network_access_enabled = true

  tags = local.common_tags
}

# La app solo lee secretos.
resource "azurerm_role_assignment" "app_key_vault_secrets_user" {
  count = var.key_vault_enabled ? 1 : 0

  scope                = azurerm_key_vault.app[0].id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
  principal_type       = "ServicePrincipal"
  description          = "NV-27: la API lee sus secretos por referencia."
}

# Quien aplica Terraform (Victor) administra los valores de los secretos.
resource "azurerm_role_assignment" "operator_key_vault_secrets_officer" {
  count = var.key_vault_enabled ? 1 : 0

  scope                = azurerm_key_vault.app[0].id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.current.object_id
  description          = "NV-27: el operador carga y rota los valores de los secretos."
}

# NV-27 R06: identidad de solo lectura para el monitoreo diario de seguridad
# (GitHub Actions con OIDC desde `main`, sin aprobación de entorno).
resource "azurerm_user_assigned_identity" "security_monitor" {
  count = var.security_monitor_enabled ? 1 : 0

  name                = "id-thehouse-u2-monitor"
  location            = azurerm_resource_group.this.location
  resource_group_name = azurerm_resource_group.this.name

  tags = local.common_tags
}

resource "azurerm_federated_identity_credential" "security_monitor_main" {
  count = var.security_monitor_enabled ? 1 : 0

  name                      = "github-main-security-monitor"
  user_assigned_identity_id = azurerm_user_assigned_identity.security_monitor[0].id
  issuer                    = "https://token.actions.githubusercontent.com"
  audience                  = ["api://AzureADTokenExchange"]
  subject                   = "${var.github_oidc_subject_prefix}:ref:refs/heads/main"
}

resource "azurerm_role_assignment" "security_monitor_log_reader" {
  count = var.security_monitor_enabled ? 1 : 0

  scope                = azurerm_log_analytics_workspace.this.id
  role_definition_name = "Log Analytics Reader"
  principal_id         = azurerm_user_assigned_identity.security_monitor[0].principal_id
  principal_type       = "ServicePrincipal"
  description          = "NV-27: el monitoreo diario solo lee la telemetría."
}
