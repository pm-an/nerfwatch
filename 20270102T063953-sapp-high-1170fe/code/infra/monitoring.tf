resource "azurerm_log_analytics_workspace" "main" {
  name                = "${local.prefix}-log"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku                 = "PerGB2018"
  retention_in_days   = local.is_prod ? 90 : 30
  tags                = local.tags
}

resource "azurerm_monitor_diagnostic_setting" "database" {
  name                       = "${local.prefix}-database-logs"
  target_resource_id         = azurerm_postgresql_flexible_server.main.id
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id

  enabled_log {
    category_group = "allLogs"
  }
}

resource "azurerm_monitor_action_group" "planners" {
  name                = "${local.prefix}-alerts"
  resource_group_name = azurerm_resource_group.main.name
  short_name          = "slackwater"
  tags                = local.tags

  email_receiver {
    name                    = "email"
    email_address           = var.alert_email
    use_common_alert_schema = true
  }
}

resource "azurerm_monitor_metric_alert" "api_errors" {
  name                = "${local.prefix}-api-5xx"
  resource_group_name = azurerm_resource_group.main.name
  description         = "The API answered with 5xx more than 5 times in 5 minutes."
  scopes              = [azurerm_container_app.api.id]
  severity            = 1
  frequency           = "PT1M"
  window_size         = "PT5M"
  tags                = local.tags

  criteria {
    metric_namespace = "Microsoft.App/containerApps"
    metric_name      = "Requests"
    aggregation      = "Total"
    operator         = "GreaterThan"
    threshold        = 5

    dimension {
      name     = "statusCodeCategory"
      operator = "Include"
      values   = ["5xx"]
    }
  }

  action {
    action_group_id = azurerm_monitor_action_group.planners.id
  }
}
