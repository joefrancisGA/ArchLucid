module "finops_tags" {
  source = "../modules/archlucid-finops-tags"

  tags     = module.finops_tags.merged_tags
  finops_environment   = var.finops_environment
  finops_cost_center   = var.finops_cost_center
}
# Grafana / folder / Prometheus rule group resource labels use `archlucid` (greenfield IaC; no `moved {}` blocks).
#
# Log Analytics workspace and daily ingestion cap (daily_quota_gb) are provisioned with the
# Container Apps stack: see azurerm_log_analytics_workspace in infra/terraform-container-apps/main.tf
# and variable log_analytics_daily_quota_gb. This monitoring root only ships metric alerts and
# optional Managed Grafana; use production.tfvars.example there to cap ingestion (e.g. 5 GB/day).

locals {
  enabled = var.enable_monitoring_stack

  cpu_alerts_enabled = local.enabled && var.container_cpu_percent_threshold > 0

  api_cpu_alert = local.cpu_alerts_enabled && length(trimspace(var.api_container_app_resource_id)) > 0

  worker_cpu_alert = local.cpu_alerts_enabled && length(trimspace(var.worker_container_app_resource_id)) > 0
}

resource "azurerm_monitor_action_group" "ops" {
  count = local.enabled ? 1 : 0

  name                = "${var.name_prefix}-ops-ag"
  resource_group_name = var.resource_group_name
  short_name          = substr(replace(var.name_prefix, "-", ""), 0, 12)

  email_receiver {
    name                    = "primary"
    email_address           = var.alert_email_address
    use_common_alert_schema = true
  }

  dynamic "webhook_receiver" {
    for_each = length(trimspace(var.alert_webhook_uri)) > 0 ? [1] : []
    content {
      name                    = "webhook"
      service_uri             = var.alert_webhook_uri
      use_common_alert_schema = true
    }
  }

  tags     = module.finops_tags.merged_tags
}

resource "azurerm_monitor_metric_alert" "api_container_cpu_high" {
  count = local.api_cpu_alert ? 1 : 0

  name                = "${var.name_prefix}-api-cpu-high"
  resource_group_name = var.resource_group_name
  scopes              = [var.api_container_app_resource_id]
  description         = "ArchLucid API Container App average CPU percent exceeded threshold over 5 minutes."
  severity            = 2
  frequency           = "PT1M"
  window_size         = "PT5M"
  enabled             = true
  auto_mitigate       = true

  criteria {
    metric_namespace = "Microsoft.App/containerApps"
    metric_name      = "CpuPercentage"
    aggregation      = "Average"
    operator         = "GreaterThan"
    threshold        = var.container_cpu_percent_threshold
  }

  action {
    action_group_id = azurerm_monitor_action_group.ops[0].id
  }

  tags     = module.finops_tags.merged_tags
}

resource "azurerm_monitor_metric_alert" "worker_container_cpu_high" {
  count = local.worker_cpu_alert ? 1 : 0

  name                = "${var.name_prefix}-worker-cpu-high"
  resource_group_name = var.resource_group_name
  scopes              = [var.worker_container_app_resource_id]
  description         = "ArchLucid Worker Container App average CPU percent exceeded threshold over 5 minutes."
  severity            = 2
  frequency           = "PT1M"
  window_size         = "PT5M"
  enabled             = true
  auto_mitigate       = true

  criteria {
    metric_namespace = "Microsoft.App/containerApps"
    metric_name      = "CpuPercentage"
    aggregation      = "Average"
    operator         = "GreaterThan"
    threshold        = var.container_cpu_percent_threshold
  }

  action {
    action_group_id = azurerm_monitor_action_group.ops[0].id
  }

  tags     = module.finops_tags.merged_tags
}

resource "azurerm_dashboard_grafana" "archlucid" {
  count = var.enable_managed_grafana ? 1 : 0

  name                              = var.grafana_name
  resource_group_name               = var.resource_group_name
  location                          = var.grafana_location
  grafana_major_version             = var.grafana_major_version
  api_key_enabled                   = var.grafana_api_key_enabled
  deterministic_outbound_ip_enabled = false
  public_network_access_enabled     = true
  sku                               = "Standard"
  zone_redundancy_enabled           = false

  identity {
    type = "SystemAssigned"
  }

  tags     = module.finops_tags.merged_tags
}

# P0-critical action group: SMS + voice (Azure-native, instant) + PagerDuty (escalating, wakes you up).
# Use this action group only for P0 alerts that threaten revenue or customer data (Improvement #46).
resource "azurerm_monitor_action_group" "critical" {
  count = local.critical_action_group_enabled ? 1 : 0

  name                = "${var.name_prefix}-critical-ag"
  resource_group_name = var.resource_group_name
  short_name          = substr(replace("${var.name_prefix}p0", "-", ""), 0, 12)

  email_receiver {
    name                    = "primary"
    email_address           = var.alert_email_address
    use_common_alert_schema = true
  }

  dynamic "sms_receiver" {
    for_each = length(trimspace(var.alert_sms_country_code)) > 0 && length(local.alert_sms_phone_number_effective) > 0 ? [1] : []
    content {
      name         = "sms-primary"
      country_code = var.alert_sms_country_code
      phone_number = local.alert_sms_phone_number_effective
    }
  }

  dynamic "voice_receiver" {
    for_each = length(trimspace(var.alert_voice_country_code)) > 0 && length(local.alert_voice_phone_number_effective) > 0 ? [1] : []
    content {
      name         = "voice-primary"
      country_code = var.alert_voice_country_code
      phone_number = local.alert_voice_phone_number_effective
    }
  }

  dynamic "webhook_receiver" {
    for_each = length(local.alert_pagerduty_webhook_uri_effective) > 0 ? [1] : []
    content {
      name                    = "pagerduty"
      service_uri             = local.alert_pagerduty_webhook_uri_effective
      use_common_alert_schema = true
    }
  }

  tags     = module.finops_tags.merged_tags
}
