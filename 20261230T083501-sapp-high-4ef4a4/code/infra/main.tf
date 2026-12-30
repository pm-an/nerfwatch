locals {
  suffix = "${var.name}-${var.environment}"

  tags = {
    application = var.name
    environment = var.environment
  }

  stages = {
    dev = {
      min_replicas          = 0
      max_replicas          = 1
      database_sku          = "B_Standard_B1ms"
      backup_days           = 7
      highly_available      = false
      vault_purge_protected = false
      web_sku               = "Free"
      log_days              = 30
    }
    prod = {
      min_replicas          = 2
      max_replicas          = 5
      database_sku          = "GP_Standard_D2ds_v5"
      backup_days           = 35
      highly_available      = true
      vault_purge_protected = true
      web_sku               = "Standard"
      log_days              = 90
    }
  }

  stage = local.stages[var.environment]
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.suffix}"
  location = var.location
  tags     = local.tags
}
