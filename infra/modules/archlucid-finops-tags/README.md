# archlucid-finops-tags

Shared FinOps tag merge for Terraform roots (TB-910): `Application = ArchLucid`, caller `tags`, optional `Environment` and `CostCenter`.

```hcl
module "finops_tags" {
  source = "../modules/archlucid-finops-tags"

  tags                 = var.tags
  finops_environment   = var.finops_environment
  finops_cost_center   = var.finops_cost_center
}

resource "azurerm_resource_group" "example" {
  tags = module.finops_tags.merged_tags
}
```