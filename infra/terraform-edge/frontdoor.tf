# Profile: top-level Front Door Standard/Premium container in Azure (one per environment).
# HTTP/3 (QUIC): Azure Front Door enables HTTP/3 by platform default for Standard/Premium.
# azurerm_cdn_frontdoor_profile has no http3 / enable_http3 argument — do not invent an IaC toggle.
resource "azurerm_cdn_frontdoor_profile" "main" {
  count = local.fd_enabled ? 1 : 0

  name                = var.front_door_profile_name
  resource_group_name = local.fd_resource_group_name
  sku_name            = "Standard_AzureFrontDoor"
  tags     = module.finops_tags.merged_tags
}

resource "azurerm_cdn_frontdoor_firewall_policy" "main" {
  count = local.fd_enabled ? 1 : 0

  name                = "${var.front_door_profile_name}waf"
  resource_group_name = local.fd_resource_group_name
  sku_name            = "Standard_AzureFrontDoor"
  enabled             = true
  mode                = "Prevention"

  # TB-903: Standard_AzureFrontDoor supports custom rules only — managed rule sets require Premium.
}

# Endpoint: customer-facing hostname attached to the profile (what DNS CNAME targets).
resource "azurerm_cdn_frontdoor_endpoint" "main" {
  count = local.fd_enabled ? 1 : 0

  name                     = "${var.front_door_profile_name}-ep"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.main[0].id

  tags     = module.finops_tags.merged_tags
}

resource "azurerm_cdn_frontdoor_origin_group" "main" {
  count = local.fd_enabled ? 1 : 0

  name                     = "${var.front_door_profile_name}-og"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.main[0].id

  load_balancing {
    additional_latency_in_milliseconds = 0
    sample_size                        = 4
    successful_samples_required        = 3
  }

  health_probe {
    interval_in_seconds = 100
    path                = var.front_door_health_probe_path
    protocol            = "Https"
    request_type        = "HEAD"
  }
}

resource "azurerm_cdn_frontdoor_origin" "main" {
  count = local.fd_enabled ? 1 : 0

  name                          = "${var.front_door_profile_name}-origin"
  cdn_frontdoor_origin_group_id = azurerm_cdn_frontdoor_origin_group.main[0].id

  enabled                        = true
  host_name                      = var.backend_hostname
  http_port                      = 80
  https_port                     = 443
  origin_host_header             = local.origin_header
  priority                       = 1
  weight                         = 1000
  certificate_name_check_enabled = true
}

resource "azurerm_cdn_frontdoor_origin" "secondary" {
  count = local.secondary_origin_enabled ? 1 : 0

  name                          = "${var.front_door_profile_name}-origin-secondary"
  cdn_frontdoor_origin_group_id = azurerm_cdn_frontdoor_origin_group.main[0].id

  enabled                        = true
  host_name                      = trimspace(var.secondary_backend_hostname)
  http_port                      = 80
  https_port                     = 443
  origin_host_header             = local.secondary_origin_header
  priority                       = 2
  weight                         = 500
  certificate_name_check_enabled = true
}

# Route: maps URL path patterns on the endpoint to an origin group (traffic steering layer).
resource "azurerm_cdn_frontdoor_route" "main" {
  count = local.fd_enabled ? 1 : 0

  name                          = "${var.front_door_profile_name}-route"
  cdn_frontdoor_endpoint_id     = azurerm_cdn_frontdoor_endpoint.main[0].id
  cdn_frontdoor_origin_group_id = azurerm_cdn_frontdoor_origin_group.main[0].id
  cdn_frontdoor_origin_ids = local.secondary_origin_enabled ? [
    azurerm_cdn_frontdoor_origin.main[0].id,
    azurerm_cdn_frontdoor_origin.secondary[0].id,
  ] : [azurerm_cdn_frontdoor_origin.main[0].id]

  patterns_to_match = local.marketing_edge_enabled ? var.api_route_patterns_when_marketing_enabled : var.route_patterns

  supported_protocols = ["Http", "Https"]

  forwarding_protocol    = "MatchRequest"
  https_redirect_enabled = true
  link_to_default_domain = true

  cdn_frontdoor_rule_set_ids = local.marketing_edge_enabled ? [] : (
    local.fd_pricing_json_redirect_enabled ? [azurerm_cdn_frontdoor_rule_set.pricing_redirects[0].id] : []
  )
}

resource "azurerm_cdn_frontdoor_security_policy" "main" {
  count = local.fd_enabled ? 1 : 0

  name                     = "${var.front_door_profile_name}-sec"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.main[0].id

  security_policies {
    firewall {
      cdn_frontdoor_firewall_policy_id = azurerm_cdn_frontdoor_firewall_policy.main[0].id

      association {
        patterns_to_match = local.front_door_waf_association_patterns

        domain {
          cdn_frontdoor_domain_id = azurerm_cdn_frontdoor_endpoint.main[0].id
        }
      }
    }
  }
}
