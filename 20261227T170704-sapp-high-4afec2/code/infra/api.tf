locals {
  api_port          = 8080
  connection_secret = "connection-string"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "${local.prefix}-cae"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.api.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  # Azure keeps its own load balancer there. Unnamed, Azure invents a name, and a name that
  # differs from the code replaces the environment.
  infrastructure_resource_group_name = "${local.prefix}-cae-managed"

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
    name                = local.connection_secret
    key_vault_secret_id = azurerm_key_vault_secret.connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.api.id
  }

  ingress {
    external_enabled           = true
    allow_insecure_connections = false
    target_port                = local.api_port

    # The board runs on another host name, so the browser asks for this permission.
    cors {
      allowed_origins = ["https://${azurerm_static_web_app.board.default_host_name}"]
      allowed_methods = ["GET", "POST", "PUT"]
      allowed_headers = ["Content-Type"]
    }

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
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.connection_secret
      }

      liveness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = "/health"

        # The API migrates the database before it answers; a restart would interrupt that.
        initial_delay = 60
      }

      readiness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = "/health"
      }
    }
  }

  # The first revision can only start when the identity may pull the image and read the secret.
  depends_on = [
    azurerm_role_assignment.api_pulls_images,
    azurerm_role_assignment.api_reads_secrets,
  ]
}
