locals {
  database_user = "slackwater"
  database_name = "slackwater"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.prefix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  version             = "16"
  sku_name            = local.production ? "GP_Standard_D2ds_v5" : "B_Standard_B1ms"
  storage_mb          = 32768

  administrator_login    = local.database_user
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.production ? 35 : 7
  geo_redundant_backup_enabled = local.production
  zone                         = "1"

  dynamic "high_availability" {
    for_each = local.production ? ["ZoneRedundant"] : []

    content {
      mode                      = high_availability.value
      standby_availability_zone = "2"
    }
  }

  tags = local.tags

  # The server can only resolve its own name once the zone is linked to the network.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]

  lifecycle {
    # Azure swaps the zones after a failover.
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = local.database_name
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
