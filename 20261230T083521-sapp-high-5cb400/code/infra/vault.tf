# Whoever applies this needs the role "Key Vault Secrets Officer" on the subscription or a level below it,
# because the vault uses role-based access and the apply writes the secret.
resource "azurerm_key_vault" "main" {
  # At most 24 characters; the environment comes first so that cutting never removes it.
  name                = trimsuffix(substr("kv-${var.environment}-${var.name}", 0, 24), "-")
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tenant_id           = var.tenant_id
  sku_name            = "standard"
  tags                = local.tags

  rbac_authorization_enabled = true
  purge_protection_enabled   = local.production
}

resource "azurerm_key_vault_secret" "connection_string" {
  name         = "connection-string-${local.suffix}"
  key_vault_id = azurerm_key_vault.main.id
  tags         = local.tags

  value = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${local.database_login}",
    # Quoted, so that a password with a semicolon stays one value.
    "Password=\"${replace(var.database_password, "\"", "\"\"")}\"",
    "SSL Mode=VerifyFull",
  ])
}

resource "azurerm_role_assignment" "api_reads_secrets" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.api.principal_id
  principal_type       = "ServicePrincipal"
}
