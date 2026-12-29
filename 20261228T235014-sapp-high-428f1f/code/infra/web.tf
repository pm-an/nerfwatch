resource "azurerm_static_web_app" "board" {
  name                = "stapp-${local.prefix}-board"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku_tier            = local.settings.board_sku
  sku_size            = local.settings.board_sku
  tags                = local.tags
}
