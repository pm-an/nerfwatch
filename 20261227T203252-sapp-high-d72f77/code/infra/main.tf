locals {
  production = var.environment == "prod"
  suffix     = "${var.name}-${var.environment}"

  # Some Azure names are limited to 24 or 32 characters.
  short_suffix = "${trimsuffix(substr(var.name, 0, 14), "-")}-${var.environment}"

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
