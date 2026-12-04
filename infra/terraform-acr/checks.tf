check "acr_geo_replication_requires_premium" {
  assert {
    condition = !local.enabled || !var.enable_geo_replication || lower(var.acr_sku) == "premium"
    error_message = "enable_geo_replication requires acr_sku = Premium."
  }
}

check "acr_geo_replication_location_required" {
  assert {
    condition = !local.enabled || !var.enable_geo_replication || length(trimspace(var.geo_replication_location)) > 0
    error_message = "When enable_geo_replication is true, set geo_replication_location."
  }
}