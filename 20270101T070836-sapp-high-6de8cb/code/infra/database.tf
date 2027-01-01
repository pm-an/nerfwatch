locals {
  database_name  = "slackwater"
  database_login = "slackwater"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                          = "psql-${local.prefix}"
  resource_group_name           = azurerm_resource_group.main.name
  location                      = azurerm_resource_group.main.location
  version                       = "16"
  sku_name                      = local.is_production ? "GP_Standard_D2s_v3" : "B_Standard_B1ms"
  storage_mb                    = 32768
  zone                          = "1"
  administrator_login           = local.database_login
  administrator_password        = var.database_password
  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false
  backup_retention_days         = local.is_production ? 35 : 7
  geo_redundant_backup_enabled  = local.is_production
  tags                          = local.tags

  dynamic "high_availability" {
    for_each = local.is_production ? ["ZoneRedundant"] : []

    content {
      mode                      = high_availability.value
      standby_availability_zone = "2"
    }
  }

  # The server can only register its name once the zone is linked to the network.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = local.database_name
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
