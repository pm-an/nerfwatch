# Whoever applies this needs the right to write secrets, such as Key Vault Secrets Officer.
resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.production
  tags                       = local.tags
}

locals {
  connection_string = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    # Quoted so that a password may hold a semicolon or a quote.
    "Password='${replace(var.database_password, "'", "''")}'",
    "SSL Mode=VerifyFull",
  ])
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${var.name}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.connection_string
  tags         = local.tags
}
