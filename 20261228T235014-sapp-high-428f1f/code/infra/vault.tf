resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.prefix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.settings.vault_purge_protect
  tags                       = local.tags
}

# Whoever applies this needs the role Key Vault Secrets Officer, for example on the subscription.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.prefix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "Npgsql connection string"
  tags         = local.tags

  # The password stands in quotes, with its own quotes doubled, because it may contain a semicolon.
  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])
}
