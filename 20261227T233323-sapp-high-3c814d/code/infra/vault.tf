resource "azurerm_key_vault" "main" {
  # Vault names are limited to 24 characters.
  name                       = "kv-${substr(var.name, 0, 14)}-${var.environment}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.production
  tags                       = local.tags
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "connection-string-${local.suffix}"
  key_vault_id = azurerm_key_vault.main.id
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])
}
