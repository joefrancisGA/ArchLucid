module "finops_tags" {
  source = "../modules/archlucid-finops-tags"

  tags     = module.finops_tags.merged_tags
  finops_environment   = var.finops_environment
  finops_cost_center   = var.finops_cost_center
}
locals {
  enabled = var.enable_storage_account

  resource_group_name = local.enabled ? (
    var.create_resource_group ? azurerm_resource_group.this[0].name : data.azurerm_resource_group.target[0].name
  ) : ""

  location = local.enabled ? (
    var.create_resource_group ? var.location : data.azurerm_resource_group.target[0].location
  ) : ""
}

data "azurerm_resource_group" "target" {
  count = local.enabled && !var.create_resource_group ? 1 : 0
  name  = var.resource_group_name
}

resource "azurerm_resource_group" "this" {
  count    = local.enabled && var.create_resource_group ? 1 : 0
  name     = var.resource_group_name
  location = var.location
  tags     = module.finops_tags.merged_tags
}

resource "azurerm_storage_account" "artifacts" {
  count = local.enabled ? 1 : 0

  name                     = var.storage_account_name
  resource_group_name      = local.resource_group_name
  location                 = local.location
  account_tier             = "Standard"
  account_kind             = "StorageV2"
  account_replication_type = var.account_replication_type

  min_tls_version               = "TLS1_2"
  https_traffic_only_enabled    = true
  public_network_access_enabled = var.public_network_access_enabled
  allow_nested_items_to_be_public = false

  blob_properties {
    versioning_enabled = true
    delete_retention_policy {
      days = 30
    }
    container_delete_retention_policy {
      days = 7
    }
  }

  identity {
    type = "SystemAssigned"
  }

  tags     = module.finops_tags.merged_tags
}

# AZU-0012: Trivy terraformplan-snapshot recognizes this resource; do not duplicate inline network_rules on the account.
resource "azurerm_storage_account_network_rules" "artifacts" {
  count = local.enabled ? 1 : 0

  storage_account_id         = azurerm_storage_account.artifacts[0].id
  default_action             = "Deny"
  bypass                     = ["AzureServices"]
  ip_rules                   = var.network_rule_ip_allowlist
  virtual_network_subnet_ids = var.network_rule_subnet_ids
}

resource "azurerm_storage_account_customer_managed_key" "artifacts" {
  count = local.enabled && var.customer_managed_key_enabled && length(trimspace(var.customer_managed_key_id)) > 0 ? 1 : 0

  storage_account_id = azurerm_storage_account.artifacts[0].id
  key_vault_key_id   = var.customer_managed_key_id
}

resource "azurerm_storage_container" "golden_manifests" {
  count = local.enabled ? 1 : 0

  name                  = "golden-manifests"
  storage_account_id    = azurerm_storage_account.artifacts[0].id
  container_access_type = "private"
}

resource "azurerm_storage_container" "artifact_bundles" {
  count = local.enabled ? 1 : 0

  name                  = "artifact-bundles"
  storage_account_id    = azurerm_storage_account.artifacts[0].id
  container_access_type = "private"
}

resource "azurerm_storage_container" "artifact_contents" {
  count = local.enabled ? 1 : 0

  name                  = "artifact-contents"
  storage_account_id    = azurerm_storage_account.artifacts[0].id
  container_access_type = "private"
}

resource "azurerm_storage_container" "azure_extractor_chunk_upload" {
  count = local.enabled ? 1 : 0

  name                  = "azure-extractor-chunk-upload"
  storage_account_id    = azurerm_storage_account.artifacts[0].id
  container_access_type = "private"
}

resource "azurerm_storage_container" "agent_traces" {
  count = local.enabled ? 1 : 0

  name                  = "agent-traces"
  storage_account_id    = azurerm_storage_account.artifacts[0].id
  container_access_type = "private"
}

resource "azurerm_storage_management_policy" "agent_trace_blob_lifecycle" {
  count = local.enabled && var.agent_trace_blob_lifecycle_enabled ? 1 : 0

  storage_account_id = azurerm_storage_account.artifacts[0].id

  rule {
    name    = "agent-traces-tier-and-expire"
    enabled = true

    filters {
      blob_types   = ["blockBlob"]
      prefix_match = ["agent-traces/"]
    }

    actions {
      base_blob {
        tier_to_cool_after_days_since_modification_greater_than = var.agent_trace_blob_cool_tier_after_days
        delete_after_days_since_modification_greater_than       = var.agent_trace_blob_delete_after_days
      }
    }
  }
}
