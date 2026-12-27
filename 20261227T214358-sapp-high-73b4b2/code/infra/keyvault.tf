locals {
  # Quoted in the connection string, so that no character can end the value or add a setting.
  quoted_password = "\"${replace(var.database_password, "\"", "\"\"")}\""
}

resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.prefix}"
  location                   = azurerm_resource_group.main.location
  resource_group_name        = azurerm_resource_group.main.name
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  tags                       = local.tags
}

# Whoever applies this needs the role "Key Vault Secrets Officer" to write the secret.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.prefix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${local.database_login}",
    "Password=${local.quoted_password}",
    "SSL Mode=VerifyFull",
  ])
}
