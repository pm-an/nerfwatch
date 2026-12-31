locals {
  database_name  = "slackwater"
  database_login = "slackwater_admin"
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                = "psql-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  version             = "16"

  administrator_login    = local.database_login
  administrator_password = var.database_password

  delegated_subnet_id           = azurerm_subnet.database.id
  private_dns_zone_id           = azurerm_private_dns_zone.database.id
  public_network_access_enabled = false

  # Zone-redundant high availability is not offered on burstable sizes.
  sku_name   = local.is_prod ? "GP_Standard_D2ds_v5" : "B_Standard_B1ms"
  storage_mb = 32768
  zone       = "1"

  backup_retention_days        = local.is_prod ? 35 : 7
  geo_redundant_backup_enabled = local.is_prod

  dynamic "high_availability" {
    for_each = local.is_prod ? ["2"] : []

    content {
      mode                      = "ZoneRedundant"
      standby_availability_zone = high_availability.value
    }
  }

  tags = local.tags

  depends_on = [azurerm_private_dns_zone_virtual_network_link.database]
}

resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = local.database_name
  server_id = azurerm_postgresql_flexible_server.main.id
  charset   = "UTF8"
  collation = "en_US.utf8"
}
