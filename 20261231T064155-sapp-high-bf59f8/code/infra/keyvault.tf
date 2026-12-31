data "azurerm_client_config" "deployer" {}

resource "azurerm_key_vault" "main" {
  name                = "kv-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tenant_id           = var.tenant_id
  sku_name            = "standard"

  rbac_authorization_enabled = true
  purge_protection_enabled   = local.is_prod

  tags = local.tags
}

# With role-based access, whoever deploys needs a role to write the secret, also as the owner of the vault.
resource "azurerm_role_assignment" "deployer_writes_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.deployer.object_id
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "${local.suffix}-connection-string"
  key_vault_id = azurerm_key_vault.main.id
  content_type = "text/plain"

  # The password is quoted, so that any character in it stays part of it.
  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${local.database_login}",
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])

  tags = local.tags

  depends_on = [azurerm_role_assignment.deployer_writes_secrets]
}
