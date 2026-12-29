resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.prefix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.is_prod ? "Standard" : "Free"
  sku_size            = local.is_prod ? "Standard" : "Free"
  tags                = local.tags
}
