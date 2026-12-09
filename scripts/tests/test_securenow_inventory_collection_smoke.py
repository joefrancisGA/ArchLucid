"""Ratchet: SecureNow inventory collection regressions stay named in the repo."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]

REQUIRED_CSHARP_TEST_NAMES = (
    "CompareQuality_Analyze_detects_storage_encryption_mismatch_when_azure_inventory_nests_file_encryption_enabled_only",
    "Load_balancer_public_ip_cites_frontend_subnet_inbound_deny",
    "Application_gateway_public_ip_cites_frontend_subnet_inbound_deny",
    "Nat_gateway_public_ip_cites_associated_subnet_inbound_deny",
    "Azure_firewall_public_ip_cites_ip_configuration_subnet_inbound_deny",
    "Indexed_nic_public_ip_reference_records_nic_attachment_without_pip_ip_configuration",
    "Materialize_emits_private_endpoint_edge_from_connections_json_without_flat_private_endpoint_id",
    "Materialize_emits_private_endpoint_edge_for_key_vault_connections_json",
    "Parse_normalizes_next_hop_arm_id_with_trailing_slash",
    "Parse_reads_application_security_group_ids_from_security_rules_json",
    "CompareQuality_Analyze_treats_sql_with_approved_private_endpoint_as_public_network_disabled",
    "CompareQuality_Analyze_treats_postgresql_flexible_with_approved_private_endpoint_as_public_network_disabled",
    "CompareQuality_Analyze_detects_service_bus_network_rule_set_default_action_mismatch",
    "CompareQuality_Analyze_treats_aks_private_cluster_as_public_network_disabled",
    "Nic_application_security_group_membership_cites_inbound_deny_on_matching_nsg_rule",
    "Bastion_public_ip_cites_ip_configuration_subnet_inbound_deny",
    "HasInboundDenyTargetingApplicationSecurityGroups_matches_destination_asg_on_deny_rule",
    "Resolve_returns_singleton_virtual_network_gateway_when_next_hop_type_without_arm_id",
    "Materialize_emits_private_endpoint_edge_for_container_registry_connections_json",
    "Materialize_emits_private_endpoint_edge_for_redis_cache_connections_json",
    "CompareQuality_Analyze_detects_event_hub_network_rule_set_default_action_mismatch",
    "CompareQuality_Analyze_treats_mysql_flexible_with_approved_private_endpoint_as_public_network_disabled",
    "CompareQuality_Analyze_detects_aks_authorized_ip_ranges_as_restricted_public_network",
    "CompareQuality_Analyze_treats_storage_with_approved_pe_and_network_acl_deny_as_public_network_disabled",
    "Build_emits_private_endpoint_dns_zone_association_from_custom_dns_configs",
    "Expand_preserves_storage_encryption_services_object",
    "Build_public_ip_to_vmss_nic_association_strips_ip_configuration_suffix",
    "Build_emits_subnet_service_endpoint_association_to_storage_in_resource_group",
    "Build_emits_private_dns_vnet_link_from_zone_embedded_virtual_network_links",
    "Expand_flattens_sql_server_network_rules_and_public_network_access",
    "CompareQuality_Analyze_detects_sql_virtual_network_rules_as_network_acl_deny",
    "CompareQuality_Analyze_detects_key_vault_network_acl_deny_as_public_network_disabled",
    "CompareQuality_Analyze_detects_storage_network_acl_ip_rules_as_default_action_deny",
    "CompareQuality_Analyze_detects_data_factory_public_network_access_mismatch",
    "CompareQuality_Analyze_detects_cosmos_virtual_network_filter_as_network_acl_deny",
    "CompareQuality_Analyze_detects_search_network_rule_set_default_action_mismatch",
    "CompareQuality_Analyze_detects_signalr_network_acls_default_action_mismatch",
    "CompareQuality_Analyze_detects_iot_hub_ip_filter_rules_as_network_acl_deny",
    "CompareQuality_Analyze_treats_sql_managed_instance_public_data_endpoint_disabled_as_public_network_disabled",
    "CompareQuality_Analyze_detects_redis_public_network_access_mismatch",
    "Build_emits_flexible_server_subnet_and_private_dns_associations",
    "Build_emits_logic_app_standard_subnet_from_site_config_property",
    "Expand_flattens_cosmos_and_iot_hub_network_properties",
    "CompareQuality_Analyze_detects_cosmos_disabled_public_with_ip_rules_as_effective_public_enabled",
    "CompareQuality_Analyze_detects_event_hub_ip_rules_as_network_acl_deny",
    "CompareQuality_Analyze_treats_hns_storage_with_network_acl_deny_as_public_network_disabled",
    "CompareQuality_Analyze_detects_redis_enterprise_public_network_access_mismatch",
    "Materialize_emits_private_endpoint_edge_for_storage_account_table_connections_json",
    "Build_emits_application_gateway_to_api_management_backend_from_fqdn",
    "Build_emits_api_management_and_netapp_subnet_associations",
    "Build_emits_machine_learning_compute_to_subnet_association",
    "Expand_flattens_search_shared_private_link_and_storage_hns_properties",
    "CompareQuality_Analyze_detects_service_bus_public_network_access_mismatch",
    "CompareQuality_Analyze_detects_sql_restrict_outbound_network_access_as_network_acl_deny",
    "CompareQuality_Analyze_detects_redis_firewall_rules_as_network_acl_deny",
    "CompareQuality_Analyze_detects_cosmos_network_acl_bypass_azure_services_as_allow",
    "Build_emits_network_security_perimeter_to_resource_from_resource_id_member",
    "Build_emits_subnet_service_endpoint_policy_association",
    "Build_emits_databricks_nsg_association_from_parameters",
    "Build_emits_ampls_embedded_scoped_resource_associations",
    "Build_emits_afd_private_link_origin_association",
    "Expand_flattens_managed_environment_vnet_configuration_and_subnet_policies",
    "Expand_flattens_databricks_public_network_and_nsg_parameters",
    "CompareQuality_Analyze_detects_app_service_ip_security_restrictions_as_network_acl_deny",
    "CompareQuality_Analyze_detects_container_registry_network_rule_ip_rules_as_deny",
    "CompareQuality_Analyze_detects_app_configuration_public_network_access_mismatch",
    "CompareQuality_Analyze_treats_managed_disk_deny_all_as_public_network_disabled",
    "Build_emits_batch18_network_associations_for_pls_kusto_and_firewall_policy",
    "Expand_flattens_batch18_app_service_acr_and_kusto_network_properties",
    "CompareQuality_Analyze_detects_app_service_scm_ip_security_restrictions_as_network_acl_deny",
    "CompareQuality_Analyze_detects_postgresql_flexible_firewall_rules_as_network_acl_deny",
    "CompareQuality_Analyze_detects_cognitive_services_network_acl_deny",
    "CompareQuality_Analyze_treats_snapshot_deny_all_as_public_network_disabled",
    "Build_emits_batch19_waf_hub_expressroute_and_policy_destination_associations",
    "Build_emits_batch20_vpn_sql_frontend_nat_and_flow_log_associations",
    "CompareQuality_Analyze_maps_container_app_external_ingress_to_public_network_enabled",
    "Build_emits_batch21_gateway_route_des_route_filter_and_traffic_manager_associations",
    "Build_emits_batch22_cmk_router_vpn_eventgrid_nat_synapse_hubroute_agw_associations",
    "Build_emits_batch23_plan_subnet_disk_cmk_and_hub_associations",
    "BuildDiagnosticSettingAssociations_emits_storage_workspace_and_event_hub_rows",
    "Build_emits_batch24_diagnostic_dr_vwan_ase_and_platform_associations",
    "Build_emits_batch25_nic_vm_dns_and_platform_associations",
    "Build_emits_batch26_firewall_data_monitor_and_backup_associations",
    "Build_emits_batch27_compute_network_and_data_associations",
    "Build_emits_batch28_data_platform_and_edge_associations",
    "Build_emits_batch29_monitor_backup_and_governance_associations",
    "CompareQuality_Analyze_detects_public_network_mismatch_when_managed_hsm_omits_public_network_access",
    "CompareQuality_Analyze_maps_api_management_internal_vnet_type_to_public_network_disabled",
    "CompareQuality_Analyze_detects_mariadb_single_server_firewall_rules_as_network_acl_deny",
)

REQUIRED_SOURCE_FILES = (
    "ArchLucid.Core/AzureExtractor/AzureInventoryPublicIpAttachmentParentResolver.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryPublicIpReverseNicAttachmentResolver.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryPrivateEndpointConnectionIdsReader.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryJsonArmIdArrayReader.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryNicApplicationSecurityGroupReader.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryNsgApplicationSecurityGroupInboundDenyMatcher.cs",
    "ArchLucid.Application/InfraEvidence/SecureNowArchitect/PublicIpAssessmentProjection.cs",
)


class SecureNowInventoryCollectionSmokeTests(unittest.TestCase):
    def test_required_regression_names_present(self) -> None:
        csharp_roots = (
            REPO_ROOT / "ArchLucid.Application.Tests",
            REPO_ROOT / "ArchLucid.Core.Tests",
            REPO_ROOT / "ArchLucid.Integrations.AzureExtractor.Tests",
        )
        corpus = "\n".join(path.read_text(encoding="utf-8") for root in csharp_roots for path in root.rglob("*.cs"))
        for name in REQUIRED_CSHARP_TEST_NAMES:
            with self.subTest(name=name):
                self.assertIn(name, corpus, msg=f"missing C# regression {name}")

    def test_required_source_files_exist(self) -> None:
        for relative in REQUIRED_SOURCE_FILES:
            with self.subTest(path=relative):
                self.assertTrue((REPO_ROOT / relative).is_file(), msg=f"missing {relative}")

    def test_public_ip_attachment_resolver_used_by_assessment(self) -> None:
        projection = (REPO_ROOT / "ArchLucid.Application/InfraEvidence/SecureNowArchitect/PublicIpAssessmentProjection.cs").read_text(
            encoding="utf-8"
        )
        self.assertRegex(
            projection,
            re.compile(r"AzureInventoryPublicIpAttachmentParentResolver\.TryCollectParentArmId"),
        )


if __name__ == "__main__":
    unittest.main()