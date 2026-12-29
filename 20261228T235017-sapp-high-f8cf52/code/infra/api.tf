locals {
  api_port    = 8080
  secret_name = "connection-string"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.apps.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

resource "azurerm_container_app" "api" {
  name                         = "ca-${local.suffix}"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"
  revision_mode                = "Single"
  tags                         = local.tags

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.api.id]
  }

  registry {
    server   = var.registry_server
    identity = azurerm_user_assigned_identity.api.id
  }

  secret {
    name                = local.secret_name
    identity            = azurerm_user_assigned_identity.api.id
    key_vault_secret_id = azurerm_key_vault_secret.connection_string.versionless_id
  }

  ingress {
    external_enabled           = true
    target_port                = local.api_port
    transport                  = "http"
    allow_insecure_connections = false

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = local.production ? 2 : 0
    max_replicas = local.production ? 5 : 1

    container {
      name   = "${var.name}-api"
      image  = var.api_image
      cpu    = 1
      memory = "2Gi"

      env {
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.secret_name
      }

      env {
        name  = "ASPNETCORE_HTTP_PORTS"
        value = tostring(local.api_port)
      }

      env {
        name  = "Cors__BoardOrigin"
        value = "https://${azurerm_static_web_app.board.default_host_name}"
      }

      liveness_probe {
        transport     = "HTTP"
        port          = local.api_port
        path          = "/health"
        initial_delay = 10
      }

      readiness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = "/health"
      }
    }
  }

  depends_on = [azurerm_role_assignment.pull_image, azurerm_role_assignment.read_secrets]
}
