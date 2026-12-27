resource "azurerm_key_vault" "main" {
  name                       = "kv-${local.prefix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  tags                       = local.tags
}

# Whoever applies this needs the role Key Vault Secrets Officer on the resource group.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.prefix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "text/plain"
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${azurerm_postgresql_flexible_server.main.administrator_login}",
    "Password=${var.database_password}",
    "SSL Mode=VerifyFull",
  ])
}
