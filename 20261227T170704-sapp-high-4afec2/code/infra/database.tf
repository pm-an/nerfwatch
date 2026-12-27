resource "azurerm_postgresql_flexible_server" "main" {
  name                = "${local.prefix}-psql"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  version             = "16"
  tags                = local.tags

  # Zone-redundant high availability needs more than a burstable server.
  sku_name   = local.is_prod ? "GP_Standard_D2ds_v5" : "B_Standard_B1ms"
  storage_mb = 32768

  administrator_login    = "slackwater"
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.is_prod ? 35 : 7
  geo_redundant_backup_enabled = local.is_prod

  dynamic "high_availability" {
    for_each = local.is_prod ? ["ZoneRedundant"] : []

    content {
      mode = high_availability.value
    }
  }

  lifecycle {
    # Azure chooses the zones and swaps them after a failover.
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }

  # The server registers itself in the zone and has to be found from the network.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "slackwater" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
