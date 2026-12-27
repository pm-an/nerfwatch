data "azurerm_client_config" "deployer" {}

resource "azurerm_key_vault" "main" {
  # Vault names are limited to 24 characters.
  name                       = "kv-${trimsuffix(substr(var.name, 0, 16), "-")}-${var.environment}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_production
  tags                       = local.tags
}

# With role-based access, whoever deploys needs a role of their own to write the secret.
resource "azurerm_role_assignment" "deployer_writes_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.deployer.object_id
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.prefix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${local.database_administrator}",
    # Quoted, so that a password may hold any character.
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])
  tags = local.tags

  depends_on = [azurerm_role_assignment.deployer_writes_secrets]
}
