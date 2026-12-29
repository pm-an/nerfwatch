resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.suffix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  version             = "16"

  administrator_login    = "slackwater"
  administrator_password = var.database_password

  # High availability needs a general purpose size.
  sku_name   = local.production ? "GP_Standard_D2ds_v5" : "B_Standard_B1ms"
  storage_mb = 32768
  zone       = "1"

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  backup_retention_days        = local.production ? 35 : 7
  geo_redundant_backup_enabled = local.production

  dynamic "high_availability" {
    for_each = local.production ? ["ZoneRedundant"] : []

    content {
      mode                      = high_availability.value
      standby_availability_zone = "2"
    }
  }

  tags = local.tags

  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "slackwater" {
  name      = "slackwater"
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
