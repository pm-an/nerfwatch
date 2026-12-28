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

  lifecycle {
    # Azure names this group itself.
    ignore_changes = [infrastructure_resource_group_name]
  }
}

resource "azurerm_container_app" "api" {
  name                         = "ca-${local.suffix}"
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
    name                = "connection-string"
    key_vault_secret_id = azurerm_key_vault_secret.connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.api.id
  }

  ingress {
    external_enabled           = true
    target_port                = 8080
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
      name   = "api-${local.suffix}"
      image  = var.api_image
      cpu    = 1
      memory = "2Gi"

      env {
        name        = "ConnectionStrings__SlackWater"
        secret_name = "connection-string"
      }

      # The API migrates the database before it listens, hence the initial delay.
      liveness_probe {
        transport     = "HTTP"
        port          = 8080
        path          = "/health"
        initial_delay = 30
      }

      readiness_probe {
        transport = "HTTP"
        port      = 8080
        path      = "/health"
      }
    }
  }

  depends_on = [
    azurerm_role_assignment.pull_image,
    azurerm_role_assignment.read_secrets,
  ]
}
