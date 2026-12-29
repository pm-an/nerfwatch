locals {
  prefix = "${var.name}-${var.environment}"

  tags = {
    application = var.name
    environment = var.environment
  }

  settings = {
    dev = {
      min_replicas        = 0
      max_replicas        = 1
      database_sku        = "B_Standard_B1ms"
      backup_days         = 7
      zone_redundant      = false
      geo_redundant       = false
      log_days            = 30
      board_sku           = "Free"
      vault_purge_protect = false
    }
    prod = {
      min_replicas        = 2
      max_replicas        = 5
      database_sku        = "GP_Standard_D2ds_v5"
      backup_days         = 35
      zone_redundant      = true
      geo_redundant       = true
      log_days            = 90
      board_sku           = "Standard"
      vault_purge_protect = true
    }
  }[var.environment]
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.prefix}"
  location = var.location
  tags     = local.tags
}
