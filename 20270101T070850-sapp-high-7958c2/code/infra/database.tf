locals {
  database_login = "harbour"

  # Quotes keep a password with a semicolon or an equals sign in one piece.
  database_connection = join(";", [
    "Host=${azurerm_postgresql_flexible_server.main.fqdn}",
    "Port=5432",
    "Database=${azurerm_postgresql_flexible_server_database.main.name}",
    "Username=${local.database_login}",
    "Password='${replace(var.database_password, "'", "''")}'",
    "SSL Mode=VerifyFull",
  ])
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                          = "${local.prefix}-psql"
  resource_group_name           = azurerm_resource_group.main.name
  location                      = azurerm_resource_group.main.location
  version                       = "16"
  sku_name                      = local.is_prod ? "GP_Standard_D2s_v3" : "B_Standard_B1ms"
  storage_mb                    = 32768
  zone                          = "1"
  administrator_login           = local.database_login
  administrator_password        = var.database_password
  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false
  backup_retention_days         = local.is_prod ? 35 : 7
  geo_redundant_backup_enabled  = local.is_prod
  tags                          = local.tags

  dynamic "high_availability" {
    for_each = local.is_prod ? [1] : []

    content {
      mode                      = "ZoneRedundant"
      standby_availability_zone = "2"
    }
  }

  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
