locals {
  web_tier = local.is_prod ? "Standard" : "Free"
}

resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.suffix}-board"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.web_tier
  sku_size            = local.web_tier
  tags                = local.tags
}
