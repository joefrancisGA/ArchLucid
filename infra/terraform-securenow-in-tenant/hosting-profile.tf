locals {
  # InTenant composes these leaves in this root, rather than in hosted wave states.
  # Reference real bindings so deleting a leaf cannot leave a valid metadata-only plan.
  required_leaf_bindings = {
    resource_group      = [azurerm_resource_group.this.id]
    workload_identities = [azurerm_user_assigned_identity.api.id, azurerm_user_assigned_identity.worker.id, azurerm_user_assigned_identity.collector.id]
    sql                 = [module.sql.sql_server_id, module.sql.app_database_id]
    storage = [
      azurerm_storage_account.app.id,
      azurerm_storage_container.handoff.id,
      azurerm_storage_container.payloads.id,
      azurerm_role_assignment.api_payloads.id,
      azurerm_role_assignment.worker_payloads.id,
    ]
    keyvault = [azurerm_key_vault.app.id, azurerm_role_assignment.api_key_vault.id, azurerm_role_assignment.worker_key_vault.id]
    openai   = [module.openai.account_id, module.openai.deployment_name]
    entra    = [azuread_application.ui.client_id, azuread_service_principal.ui.id]
    private_network = [
      module.private.virtual_network_id,
      module.private.sql_private_endpoint_id,
      module.private.blob_private_endpoint_id,
      module.private.key_vault_private_endpoint_id,
      module.private.openai_private_endpoint_id,
    ]
    collection = [
      azurerm_automation_account.collector.id,
      azurerm_automation_runbook.collector.id,
      azurerm_automation_schedule.collector.id,
      azurerm_automation_job_schedule.collector.id,
      azurerm_role_assignment.collector_reader_install.id,
      azurerm_role_assignment.collector_handoff.id,
      azurerm_role_assignment.api_handoff_reader.id,
      azurerm_role_assignment.api_run_now.id,
    ]
    monitoring = [azurerm_log_analytics_workspace.this.id, azurerm_monitor_diagnostic_setting.automation.id]
  }

  extra_collection_scopes = toset(var.collection_reader_resource_group_ids)
  extra_cost_scopes       = var.enable_cost_collection ? local.extra_collection_scopes : toset([])
  private_ingress_count   = var.enable_private_ingress ? 1 : 0
  optional_leaves_match_selection = {
    private_ingress = alltrue([
      for instances in [
        azurerm_subnet.container_apps,
        azurerm_container_app_environment.this,
        azurerm_container_app.api,
        azurerm_container_app.worker,
        azurerm_container_app.ui,
      ] : length(instances) == local.private_ingress_count
    ])
    cost_collection = (
      length(azurerm_role_assignment.collector_cost_install) == (var.enable_cost_collection ? 1 : 0) &&
      length(azurerm_role_assignment.collector_cost_extra) == length(local.extra_cost_scopes) &&
      alltrue([for scope in keys(azurerm_role_assignment.collector_cost_extra) : contains(local.extra_cost_scopes, scope)])
    )
    extra_collection_scopes = (
      length(azurerm_role_assignment.collector_reader_extra) == length(local.extra_collection_scopes) &&
      alltrue([for scope in keys(azurerm_role_assignment.collector_reader_extra) : contains(local.extra_collection_scopes, scope)])
    )
  }
}
