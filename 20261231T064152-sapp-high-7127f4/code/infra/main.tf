locals {
  prefix = "${var.name}-${var.environment}"

  tags = {
    application = var.name
    environment = var.environment
  }

  settings = {
    dev = {
      min_replicas          = 0
      max_replicas          = 1
      database_sku          = "B_Standard_B1ms"
      backup_days           = 7
      geo_redundant_backup  = false
      high_availability     = false
      vault_purge_protected = false
      web_sku               = "Free"
      log_days              = 30
    }
    prod = {
      min_replicas          = 2
      max_replicas          = 5
      database_sku          = "GP_Standard_D2ds_v5"
      backup_days           = 35
      geo_redundant_backup  = true
      high_availability     = true
      vault_purge_protected = true
      web_sku               = "Standard"
      log_days              = 90
    }
  }[var.environment]
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.prefix}"
  location = var.location
  tags     = local.tags
}
