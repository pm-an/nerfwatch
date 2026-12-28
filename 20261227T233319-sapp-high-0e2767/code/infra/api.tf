locals {
  api_port          = 8080
  health_path       = "/health"
  connection_secret = "database-connection"
  consumption       = "Consumption"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${local.name}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.api.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  workload_profile {
    name                  = local.consumption
    workload_profile_type = local.consumption
  }
}

resource "azurerm_container_app" "api" {
  name                         = "ca-${local.name}-api"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = local.consumption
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
    name                = local.connection_secret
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
  }

  template {
    min_replicas = local.is_production ? 2 : 0
    max_replicas = local.is_production ? 5 : 1

    container {
      name   = "api"
      image  = var.api_image
      cpu    = 0.5
      memory = "1Gi"

      env {
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.connection_secret
      }

      liveness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = local.health_path
      }

      readiness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = local.health_path
      }
    }
  }

  # The identity must be able to pull the image and read the secret before the first revision starts.
  depends_on = [
    azurerm_role_assignment.pull_image,
    azurerm_role_assignment.read_secrets,
  ]
}
