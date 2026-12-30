locals {
  database_name  = "slackwater"
  database_login = "slackwater"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  version             = "16"
  tags                = local.tags

  # High availability is not offered on the burstable tier.
  sku_name   = local.production ? "GP_Standard_D2ds_v5" : "B_Standard_B1ms"
  storage_mb = 32768

  administrator_login    = local.database_login
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.production ? 35 : 7
  geo_redundant_backup_enabled = local.production

  dynamic "high_availability" {
    for_each = local.production ? ["ZoneRedundant"] : []

    content {
      mode = high_availability.value
    }
  }

  # Azure chooses the zones and swaps them on a failover.
  lifecycle {
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }

  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = local.database_name
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
