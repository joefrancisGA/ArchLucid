output "resource_group_name" {
  value       = azurerm_resource_group.this.name
  description = "Resource group for this in-tenant install."
}

output "virtual_network_id" {
  value       = module.private.virtual_network_id
  description = "VNet that hosts private endpoints and, when enabled, Container Apps."
}

output "sql_server_fqdn" {
  value       = module.sql.sql_server_fqdn
  description = "SQL server FQDN. Clients inside the VNet resolve it through the private DNS zone."
}

output "handoff_container_name" {
  value       = azurerm_storage_container.handoff.name
  description = "Blob container that receives securenow-collection/runs/{runId}/ objects."
}

output "collector_identity_principal_id" {
  value       = azurerm_user_assigned_identity.collector.principal_id
  description = "Principal id of the collection agent identity."
}

output "api_identity_principal_id" {
  value       = azurerm_user_assigned_identity.api.principal_id
  description = "Principal id of the API identity. It holds Automation Job Operator for Run now."
}

output "ui_application_client_id" {
  value       = azuread_application.ui.client_id
  description = "Entra application client id for the UI. No client secret is created."
}

output "private_ingress_enabled" {
  value       = var.enable_private_ingress
  description = "Whether the Container Apps environment and its internal load balancer were requested."
}

output "hosting_profile" {
  description = "Required and optional infrastructure leaves composed by the InTenant root."
  value = {
    hosting_mode    = "InTenant"
    required_leaves = keys(local.required_leaf_bindings)
    optional_leaves = keys(local.optional_leaves_match_selection)
  }

  precondition {
    # anytrue detects a known missing binding even while other IDs are unknown.
    condition = !anytrue([
      for bindings in values(local.required_leaf_bindings) : anytrue([
        for binding in bindings : !try(length(trimspace(binding)) > 0, false)
      ])
    ])
    error_message = "InTenant is missing a required infrastructure leaf binding."
  }

  precondition {
    condition     = alltrue(values(local.optional_leaves_match_selection))
    error_message = "InTenant optional infrastructure does not match the selected hosting profile."
  }

  precondition {
    condition = !var.enable_private_ingress || alltrue([
      for image in [var.api_container_image, var.worker_container_image, var.ui_container_image] :
      can(regex("^[^@\\s]+@sha256:[0-9a-f]{64}$", image))
    ])
    error_message = "Private ingress requires API, worker, and UI images pinned with a full @sha256: digest."
  }
}
