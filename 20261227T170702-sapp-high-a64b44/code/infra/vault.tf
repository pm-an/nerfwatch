resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.prefix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.size.vault_purge_protected
  tags                       = local.tags
}

# Whoever applies this code needs the role Key Vault Secrets Officer, for example on the subscription.
resource "azurerm_key_vault_secret" "database_connection" {
  name         = "${local.prefix}-database-connection"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "Npgsql connection string"
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password=${var.database_password}",
    "SSL Mode=VerifyFull",
  ])
}
