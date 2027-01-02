locals {
  api_port        = 8080
  health_path     = "/health"
  database_secret = "database-connection"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "${local.prefix}-cae"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.api.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

resource "azurerm_container_app" "api" {
  name                         = "${local.prefix}-api"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  workload_profile_name        = "Consumption"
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
    name                = local.database_secret
    identity            = azurerm_user_assigned_identity.api.id
    key_vault_secret_id = azurerm_key_vault_secret.database_connection.versionless_id
  }

  ingress {
    external_enabled           = true
    allow_insecure_connections = false
    target_port                = local.api_port

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }

    # The board has an address of its own, so its browser needs leave to call the API.
    cors {
      allowed_origins = ["https://${azurerm_static_web_app.board.default_host_name}"]
      allowed_methods = ["GET", "POST", "PUT"]
      allowed_headers = ["Content-Type"]
    }
  }

  template {
    min_replicas = local.is_prod ? 2 : 0
    max_replicas = local.is_prod ? 5 : 1

    container {
      name   = "api"
      image  = var.api_image
      cpu    = 0.5
      memory = "1Gi"

      env {
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.database_secret
      }

      liveness_probe {
        transport     = "HTTP"
        port          = local.api_port
        path          = local.health_path
        initial_delay = 20
      }

      readiness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = local.health_path
      }
    }
  }

  depends_on = [
    azurerm_role_assignment.api_pulls_image,
    azurerm_role_assignment.api_reads_secrets,
  ]
}
