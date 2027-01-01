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

resource "azurerm_key_vault_secret" "database_connection" {
  name         = "${local.prefix}-database-connection"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.database_connection
  content_type = "Npgsql connection string"
  tags         = local.tags

  depends_on = [azurerm_role_assignment.deployer_writes_secrets]
}
