resource "azurerm_postgresql_flexible_server" "main" {
  name                          = "psql-${local.prefix}"
  resource_group_name           = azurerm_resource_group.main.name
  location                      = azurerm_resource_group.main.location
  version                       = "16"
  sku_name                      = local.size.database_sku
  storage_mb                    = 32768
  zone                          = "1"
  administrator_login           = "slackwater_admin"
  administrator_password        = var.database_password
  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false
  backup_retention_days         = local.size.backup_retention_days
  geo_redundant_backup_enabled  = local.size.database_is_redundant
  tags                          = local.tags

  dynamic "high_availability" {
    for_each = local.size.database_is_redundant ? ["2"] : []

    content {
      mode                      = "ZoneRedundant"
      standby_availability_zone = high_availability.value
    }
  }

  # The server looks up its own name in the zone while it is created.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "slackwater" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
