module "finops_tags" {
  source = "../modules/archlucid-finops-tags"

  tags     = module.finops_tags.merged_tags
  finops_environment   = var.finops_environment
  finops_cost_center   = var.finops_cost_center
}
# Private networking / private endpoints — Terraform resource labels use `archlucid` naming (greenfield IaC).
# Rename via `terraform state mv` during a planned maintenance window.
# Greenfield IaC — see docs/library/V1_DEFERRED.md §3 (no brownfield state mv).

locals {
  pe_enabled = var.enable_private_data_plane

  pe_location = local.pe_enabled ? (
    var.create_resource_group ? var.location : (
      length(trimspace(var.resource_group_location)) > 0 ? var.resource_group_location : data.azurerm_resource_group.target[0].location
    )
  ) : ""
}

data "azurerm_resource_group" "target" {
  count = local.pe_enabled && !var.create_resource_group && length(trimspace(var.resource_group_location)) == 0 ? 1 : 0
  name  = var.resource_group_name
}

resource "azurerm_resource_group" "this" {
  count    = local.pe_enabled && var.create_resource_group ? 1 : 0
  name     = var.resource_group_name
  location = var.location
  tags     = module.finops_tags.merged_tags
}

locals {
  pe_resource_group_name = local.pe_enabled ? (
    var.create_resource_group ? azurerm_resource_group.this[0].name : var.resource_group_name
  ) : ""
}
