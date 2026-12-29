resource "azurerm_postgresql_flexible_server" "main" {
  name                          = "psql-${local.prefix}"
  resource_group_name           = azurerm_resource_group.main.name
  location                      = azurerm_resource_group.main.location
  version                       = "16"
  sku_name                      = local.settings.database_sku
  storage_mb                    = 32768
  administrator_login           = "slackwater"
  administrator_password        = var.database_password
  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false
  backup_retention_days         = local.settings.backup_days
  geo_redundant_backup_enabled  = local.settings.geo_redundant
  tags                          = local.tags

  dynamic "high_availability" {
    for_each = local.settings.zone_redundant ? [1] : []

    content {
      mode = "ZoneRedundant"
    }
  }

  # Azure picks the zones and swaps them on a failover. That must not look like a change to undo.
  lifecycle {
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }

  # The server looks up its own name in the zone as soon as it starts.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
}
