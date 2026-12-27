locals {
  database_administrator = "slackwater_admin"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.prefix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  version             = "16"

  # High availability is not offered for the burstable sizes.
  sku_name   = local.is_production ? "GP_Standard_D2s_v3" : "B_Standard_B1ms"
  storage_mb = 32768
  zone       = "1"

  administrator_login    = local.database_administrator
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.is_production ? 35 : 7
  geo_redundant_backup_enabled = local.is_production

  dynamic "high_availability" {
    for_each = local.is_production ? ["ZoneRedundant"] : []

    content {
      mode                      = high_availability.value
      standby_availability_zone = "2"
    }
  }

  tags = local.tags

  lifecycle {
    # A failover swaps the zones; applying again must not swap them back.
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
