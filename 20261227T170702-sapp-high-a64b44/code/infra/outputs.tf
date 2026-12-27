output "api_url" {
  description = "Public address of the API."
  value       = "https://${azurerm_container_app.api.ingress[0].fqdn}"
}

output "web_url" {
  description = "Public address of the board."
  value       = "https://${azurerm_static_web_app.board.default_host_name}"
}
