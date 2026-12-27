locals {
  api_port    = 8080
  secret_name = "connection-string"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${local.prefix}"
  location                   = azurerm_resource_group.main.location
  resource_group_name        = azurerm_resource_group.main.name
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
  name                         = "ca-${local.prefix}-api"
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
    name                = local.secret_name
    identity            = azurerm_user_assigned_identity.api.id
    key_vault_secret_id = azurerm_key_vault_secret.connection_string.versionless_id
  }

  ingress {
    external_enabled           = true
    target_port                = local.api_port
    transport                  = "auto"
    allow_insecure_connections = false

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = local.is_prod ? 2 : 0
    max_replicas = local.is_prod ? 5 : 1

    container {
      name   = "ca-${local.prefix}-api"
      image  = var.api_image
      cpu    = 0.5
      memory = "1Gi"

      env {
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.secret_name
      }

      liveness_probe {
        transport        = "HTTP"
        port             = local.api_port
        path             = "/health"
        initial_delay    = 10
        interval_seconds = 10
      }

      readiness_probe {
        transport        = "HTTP"
        port             = local.api_port
        path             = "/health"
        interval_seconds = 10
      }
    }
  }

  # The first revision already pulls the image and reads the secret.
  depends_on = [
    azurerm_role_assignment.api_pulls_images,
    azurerm_role_assignment.api_reads_secrets,
  ]
}
