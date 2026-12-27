locals {
  # A vault name has at most 24 characters.
  vault_name = format("%s-%s", trimsuffix(substr("kv-${var.name}", 0, 19), "-"), var.environment)

  # Quoted, because a password may contain characters that end a value in a connection string.
  database_connection = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password='${replace(var.database_password, "'", "''")}'",
    "SSL Mode=VerifyFull",
  ])
}

# Whoever applies this needs the role "Key Vault Secrets Officer" on the subscription or resource group.
resource "azurerm_key_vault" "main" {
  name                       = local.vault_name
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  soft_delete_retention_days = local.is_prod ? 90 : 7
  tags                       = local.tags
}

resource "azurerm_key_vault_secret" "database_connection" {
  name         = "${local.suffix}-database-connection"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.database_connection
  content_type = "text/plain"
  tags         = local.tags
}
