locals {
  api_port              = 8080
  health_path           = "/health"
  workload_profile      = "Consumption"
  connection_secret     = "connection-string"
  connection_string_env = "ConnectionStrings__SlackWater"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.api.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  workload_profile {
    name                  = local.workload_profile
    workload_profile_type = "Consumption"
  }
}

resource "azurerm_container_app" "api" {
  name                         = "ca-${local.suffix}-api"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = local.workload_profile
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
    key_vault_secret_id = azurerm_key_vault_secret.connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.api.id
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
    min_replicas = local.is_prod ? 2 : 0
    max_replicas = local.is_prod ? 5 : 1

    container {
      name   = "api"
      image  = var.api_image
      cpu    = 0.5
      memory = "1Gi"

      env {
        name        = local.connection_string_env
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

  # The first revision pulls its image and reads its secret at once, so both roles must exist before it.
  depends_on = [
    azurerm_role_assignment.pull_image,
    azurerm_role_assignment.read_secrets,
  ]
}
