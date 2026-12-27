locals {
  api_port                 = 8080
  health_path              = "/health"
  connection_string_secret = "connection-string"
}

resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  infrastructure_subnet_id   = azurerm_subnet.containers.id
  logs_destination           = "log-analytics"
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  # Azure creates this group for its own parts. Without a fixed name every plan would replace the environment.
  infrastructure_resource_group_name = "rg-${local.suffix}-managed"

  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

resource "azurerm_container_app" "api" {
  name                         = "ca-${local.suffix}-api"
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
    name                = local.connection_string_secret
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
        name        = "ConnectionStrings__SlackWater"
        secret_name = local.connection_string_secret
      }

      liveness_probe {
        transport     = "HTTP"
        port          = local.api_port
        path          = local.health_path
        initial_delay = 10
      }

      readiness_probe {
        transport = "HTTP"
        port      = local.api_port
        path      = local.health_path
      }
    }
  }

  depends_on = [
    azurerm_role_assignment.pull_image,
    azurerm_role_assignment.read_secrets,
  ]
}
