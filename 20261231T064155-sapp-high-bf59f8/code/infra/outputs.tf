output "api_url" {
  description = "Where the API answers."
  value       = "https://${azurerm_container_app.api.ingress[0].fqdn}"
}

output "web_url" {
  description = "Where the board is served."
  value       = "https://${azurerm_static_web_app.web.default_host_name}"
}
