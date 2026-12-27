locals {
  database_login = "slackwater"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.prefix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  version             = "16"
  sku_name            = local.is_prod ? "GP_Standard_D2s_v3" : "B_Standard_B1ms"
  storage_mb          = 32768
  zone                = "1"

  administrator_login    = local.database_login
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.is_prod ? 35 : 7
  geo_redundant_backup_enabled = local.is_prod

  dynamic "high_availability" {
    for_each = local.is_prod ? [1] : []

    content {
      mode                      = "ZoneRedundant"
      standby_availability_zone = "2"
    }
  }

  tags = local.tags

  # The server cannot be created before its zone is linked to the network.
  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]

  lifecycle {
    # A failover swaps the zones; that is not a change to undo.
    ignore_changes = [zone, high_availability[0].standby_availability_zone]
  }
}

resource "azurerm_postgresql_flexible_server_database" "slackwater" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
