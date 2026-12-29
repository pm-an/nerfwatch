locals {
  # Quoted, so that a password may contain any character.
  quoted_password = format("\"%s\"", replace(var.database_password, "\"", "\"\""))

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
  name                       = "kv-${local.prefix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = var.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod
  tags                       = local.tags
}

# Whoever applies this needs the role Key Vault Secrets Officer on the subscription or the resource group.
resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.prefix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  value        = local.connection_string
  tags         = local.tags
}
