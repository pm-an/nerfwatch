locals {
  web_plan = local.is_production ? "Standard" : "Free"
}

resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.name}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.web_plan
  sku_size            = local.web_plan
  tags                = local.tags
}
