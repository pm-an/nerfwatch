locals {
  web_sku = local.is_production ? "Standard" : "Free"
}

resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.prefix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.web_sku
  sku_size            = local.web_sku
  tags                = local.tags
}
