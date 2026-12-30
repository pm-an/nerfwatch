resource "azurerm_postgresql_flexible_server" "main" {
  name                          = "psql-${local.suffix}"
  resource_group_name           = azurerm_resource_group.main.name
  location                      = azurerm_resource_group.main.location
  version                       = "16"
  sku_name                      = local.stage.database_sku
  storage_mb                    = 32768
  administrator_login           = "slackwater"
  administrator_password        = var.database_password
  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false
  backup_retention_days         = local.stage.backup_days
  geo_redundant_backup_enabled  = local.stage.highly_available
  tags                          = local.tags

  dynamic "high_availability" {
    for_each = local.stage.highly_available ? ["ZoneRedundant"] : []

    content {
      mode = high_availability.value
    }
  }

  # Azure picks the zones and swaps them after a failover.
  lifecycle {
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }

  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "slackwater" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
