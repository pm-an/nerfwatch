resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.production ? "Standard" : "Free"
  sku_size            = local.production ? "Standard" : "Free"
  tags                = local.tags
}
