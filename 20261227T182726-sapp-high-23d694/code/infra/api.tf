locals {
  api_port          = 8080
  health_path       = "/health"
  connection_secret = "database-connection"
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

  lifecycle {
    # Azure names the resource group of its own infrastructure.
    ignore_changes = [infrastructure_resource_group_name]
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
    name                = local.connection_secret
    identity            = azurerm_user_assigned_identity.api.id
    key_vault_secret_id = azurerm_key_vault_secret.database.versionless_id
  }

  ingress {
    external_enabled           = true
    allow_insecure_connections = false
    target_port                = local.api_port
    transport                  = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = local.settings.min_replicas
    max_replicas = local.settings.max_replicas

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

  # The first revision only starts when it can pull its image and read its secret.
  depends_on = [
    azurerm_role_assignment.api_pulls_image,
    azurerm_role_assignment.api_reads_secrets,
  ]
}
