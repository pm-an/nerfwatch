locals {
  prefix = "${var.name}-${var.environment}"

  tags = {
    application = var.name
    environment = var.environment
  }

  sizes = {
    dev = {
      min_replicas          = 0
      max_replicas          = 1
      database_sku          = "B_Standard_B1ms"
      database_is_redundant = false
      backup_retention_days = 7
      log_retention_days    = 30
      vault_purge_protected = false
      web_sku               = "Free"
    }
    prod = {
      min_replicas          = 2
      max_replicas          = 5
      database_sku          = "GP_Standard_D2s_v3"
      database_is_redundant = true
      backup_retention_days = 35
      log_retention_days    = 90
      vault_purge_protected = true
      web_sku               = "Standard"
    }
  }

  size = local.sizes[var.environment]
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.prefix}"
  location = var.location
  tags     = local.tags
}
