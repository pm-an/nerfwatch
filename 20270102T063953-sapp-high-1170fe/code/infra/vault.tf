locals {
  connection_string = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password='${replace(var.database_password, "'", "''")}'",
    "SSL Mode=VerifyFull",
  ])
}

resource "azurerm_key_vault" "main" {
  name                       = "${local.prefix}-kv"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  tags                       = local.tags
}

# Whoever applies this code needs the role Key Vault Secrets Officer on the subscription to write the secret.
resource "azurerm_key_vault_secret" "database_connection" {
  name         = "${local.prefix}-database-connection"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.connection_string
  content_type = "text/plain"
  tags         = local.tags
}
