# The board is built with VITE_API_URL set to the api_url output.
resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.production ? "Standard" : "Free"
  sku_size            = local.production ? "Standard" : "Free"
  tags                = local.tags
}
