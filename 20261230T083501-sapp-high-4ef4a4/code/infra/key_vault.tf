locals {
  # Quoted, so that a password with a semicolon or a quote stays one value.
  quoted_password = "\"${replace(var.database_password, "\"", "\"\"")}\""

  connection_string = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password=${local.quoted_password}",
    "SSL Mode=VerifyFull",
  ])
}

resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.stage.vault_purge_protected
  tags                       = local.tags
}

# Whoever applies this needs the role Key Vault Secrets Officer, because the vault has no access policies.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.suffix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.connection_string
  content_type = "Npgsql connection string"
  tags         = local.tags
}
