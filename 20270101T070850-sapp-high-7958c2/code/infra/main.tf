locals {
  prefix  = "${var.name}-${var.environment}"
  is_prod = var.environment == "prod"

  tags = {
    application = var.name
    environment = var.environment
  }
}

resource "azurerm_resource_group" "main" {
  name     = "${local.prefix}-rg"
  location = var.location
  tags     = local.tags
}
