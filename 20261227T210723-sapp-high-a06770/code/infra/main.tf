locals {
  prefix        = "${var.name}-${var.environment}"
  is_production = var.environment == "prod"

  tags = {
    application = var.name
    environment = var.environment
  }
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.prefix}"
  location = var.location
  tags     = local.tags
}
