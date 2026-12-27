output "api_url" {
  description = "Address of the API. The board is built with it as VITE_API_URL."
  value       = "https://${azurerm_container_app.api.ingress[0].fqdn}"
}

output "web_url" {
  description = "Address of the board."
  value       = "https://${azurerm_static_web_app.board.default_host_name}"
}
