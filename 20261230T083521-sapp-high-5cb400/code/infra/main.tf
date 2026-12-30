locals {
  production = var.environment == "prod"
  suffix     = "${var.name}-${var.environment}"

  tags = {
    application = var.name
    environment = var.environment
  }
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${local.suffix}"
  location = var.location
  tags     = local.tags
}
