resource "azurerm_key_vault" "main" {
  name                = "kv-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tenant_id           = var.tenant_id
  sku_name            = "standard"
  tags                = local.tags

  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  soft_delete_retention_days = 7
}

# Whoever applies this code needs the role Key Vault Secrets Officer. That role is granted outside this code, so that the only
# access it hands out is the one of the API.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${var.name}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "Npgsql connection string"
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.slackwater.name}",
    "Username=${local.database_login}",
    "Password=${var.database_password}",
    "SSL Mode=VerifyFull",
  ])
}
