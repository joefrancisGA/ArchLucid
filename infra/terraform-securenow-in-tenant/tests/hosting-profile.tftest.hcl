# Run terraform test after init -backend=false. All tests are plan-only.
mock_provider "azurerm" {
  mock_data "azurerm_client_config" {
    defaults = {
      tenant_id = "00000000-0000-0000-0000-000000000002"
    }
  }
}
mock_provider "azuread" {}
mock_provider "azapi" {}

# terraform-private has its own legacy provider configurations. Override the child
# module boundary so a test cannot configure its real provider or contact Azure.
override_module {
  target = module.private
  outputs = {
    private_data_plane_enabled    = true
    virtual_network_id            = "mock-vnet"
    sql_private_endpoint_id       = "mock-sql-endpoint"
    blob_private_endpoint_id      = "mock-blob-endpoint"
    key_vault_private_endpoint_id = "mock-keyvault-endpoint"
    openai_private_endpoint_id    = "mock-openai-endpoint"
  }
}

# The shared SQL module currently cannot plan with null monitoring inputs.
# Test the profile at its SQL binding boundary, not the SQL child module.
override_module {
  target = module.sql
  outputs = {
    sql_server_id                               = "mock-sql-server"
    app_database_id                             = "mock-sql-database"
    sql_server_fqdn                             = "sql.example.invalid"
    managed_identity_connection_string_template = "Server=sql.example.invalid;Database=fixture;Authentication=Active Directory Default;"
    public_network_access_enabled               = false
  }
}

variables {
  location              = "eastus"
  name_prefix           = "securenow-fixture"
  edition               = "Uhg"
  entra_admin_login     = "SecureNow fixture administrators"
  entra_admin_object_id = "00000000-0000-0000-0000-000000000001"
  sql_admin_password    = "unused-test-password"
}

run "private_ingress_is_opt_in" {
  command = plan

  assert {
    condition = (
      output.hosting_profile.hosting_mode == "InTenant" &&
      toset(output.hosting_profile.required_leaves) == toset([
        "collection", "entra", "keyvault", "monitoring", "openai", "private_network",
        "resource_group", "sql", "storage", "workload_identities",
      ]) &&
      toset(output.hosting_profile.optional_leaves) == toset([
        "private_ingress", "cost_collection", "extra_collection_scopes",
      ]) &&
      length(azurerm_container_app.api) == 0 &&
      length(azurerm_container_app.worker) == 0 &&
      length(azurerm_container_app.ui) == 0 &&
      length(azurerm_role_assignment.collector_cost_install) == 0 &&
      length(azurerm_role_assignment.collector_reader_extra) == 0
    )
    error_message = "InTenant must declare its base leaves without enabling private ingress or optional collection scopes by default."
  }
}

run "private_ingress_preserves_customer_pins" {
  command = plan

  variables {
    enable_private_ingress = true
    api_container_image    = "registry.example.invalid/api@sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
    worker_container_image = "registry.example.invalid/worker@sha256:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    ui_container_image     = "registry.example.invalid/ui@sha256:cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc"
  }

  assert {
    condition = (
      output.private_ingress_enabled &&
      azurerm_container_app_environment.this[0].internal_load_balancer_enabled &&
      !azurerm_container_app.api[0].ingress[0].external_enabled &&
      !azurerm_container_app.ui[0].ingress[0].external_enabled &&
      azurerm_container_app.api[0].template[0].container[0].image == var.api_container_image &&
      azurerm_container_app.worker[0].template[0].container[0].image == var.worker_container_image &&
      azurerm_container_app.ui[0].template[0].container[0].image == var.ui_container_image
    )
    error_message = "Opt-in ingress must stay internal and use all three customer-supplied digest pins."
  }
}

run "optional_collection_roles_are_scoped" {
  command = plan

  variables {
    enable_cost_collection = true
    collection_reader_resource_group_ids = [
      "/subscriptions/00000000-0000-0000-0000-000000000003/resourceGroups/additional-fixture",
    ]
  }

  assert {
    condition = (
      length(azurerm_role_assignment.collector_cost_install) == 1 &&
      toset(keys(azurerm_role_assignment.collector_cost_extra)) == toset(var.collection_reader_resource_group_ids) &&
      toset(keys(azurerm_role_assignment.collector_reader_extra)) == toset(var.collection_reader_resource_group_ids)
    )
    error_message = "Optional Reader and Cost Management Reader assignments must be limited to the selected resource groups."
  }
}

run "private_ingress_with_truncated_pin_fails_plan" {
  command = plan

  variables {
    enable_private_ingress = true
    api_container_image    = "registry.example.invalid/api@sha256:abcd"
    worker_container_image = "registry.example.invalid/worker@sha256:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    ui_container_image     = "registry.example.invalid/ui@sha256:cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc"
  }

  expect_failures = [output.hosting_profile]
}

run "missing_collection_binding_fails_plan" {
  command = plan

  override_resource {
    target          = azurerm_automation_job_schedule.collector
    override_during = plan
    values = {
      id = ""
    }
  }

  expect_failures = [output.hosting_profile]
}
