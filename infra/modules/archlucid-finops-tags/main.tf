locals {
  merged_tags = merge(
    { Application = "ArchLucid" },
    var.tags,
    length(trimspace(var.finops_environment)) > 0 ? { Environment = trimspace(var.finops_environment) } : {},
    length(trimspace(var.finops_cost_center)) > 0 ? { CostCenter = trimspace(var.finops_cost_center) } : {}
  )
}