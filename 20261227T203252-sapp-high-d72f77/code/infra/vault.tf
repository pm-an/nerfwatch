data "azurerm_client_config" "deployer" {}

resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.short_suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.production
  tags                       = local.tags
}

# With role-based access, whoever deploys needs a role of their own to write the secret.
resource "azurerm_role_assignment" "deployer_writes_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.deployer.object_id
}

resource "azurerm_role_assignment" "api_reads_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.api.principal_id
  principal_type       = "ServicePrincipal"
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "connection-string"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "Npgsql connection string"
  tags         = local.tags

  # The password is quoted, so that any character in it is taken literally.
  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${local.database_login}",
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])

  depends_on = [azurerm_role_assignment.deployer_writes_secrets]
}
