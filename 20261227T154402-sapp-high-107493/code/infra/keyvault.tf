resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  tags                       = local.tags
}

# Whoever applies this needs the role "Key Vault Secrets Officer" to write the secret.
resource "azurerm_key_vault_secret" "database_connection" {
  name         = "${var.name}-database-connection"
  key_vault_id = azurerm_key_vault.main.id
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    # Quoted, so that a password with a semicolon does not end the value.
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])
}
