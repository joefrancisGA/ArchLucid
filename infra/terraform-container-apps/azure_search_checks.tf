check "azure_search_consumed_location" {
  assert {
    condition = !local.azure_search_service_configured || length(data.azapi_resource.search_consumed_arm) == 0 || (
      lower(try(
        data.azapi_resource.search_consumed_arm[0].location,
        data.azapi_resource.search_consumed_arm[0].output.location,
        ""
      )) == lower(trimspace(var.azure_search_expected_location))
    )
    error_message = "Consumed Azure AI Search region must match azure_search_expected_location."
  }
}

check "azure_search_minimum_replica_count" {
  assert {
    condition = !local.azure_search_service_configured || length(data.azurerm_search_service.search_consumed) == 0 || (
      data.azurerm_search_service.search_consumed[0].replica_count >= var.azure_search_minimum_replica_count
    )
    error_message = "Consumed Search replica_count is below azure_search_minimum_replica_count (see docs/library/PLATFORM_CAPACITY_PLAN.md)."
  }
}

check "azure_search_minimum_partition_count" {
  assert {
    condition = !local.azure_search_service_configured || length(data.azurerm_search_service.search_consumed) == 0 || (
      data.azurerm_search_service.search_consumed[0].partition_count >= var.azure_search_minimum_partition_count
    )
    error_message = "Consumed Search partition_count is below azure_search_minimum_partition_count (see docs/library/PLATFORM_CAPACITY_PLAN.md)."
  }
}