"""Ratchet: SecureNow inventory collection regressions stay named in the repo."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]

REQUIRED_CSHARP_TEST_NAMES = (
    "CompareQuality_Analyze_detects_storage_encryption_mismatch_when_azure_inventory_nests_file_encryption_enabled_only",
    "Load_balancer_public_ip_cites_frontend_subnet_inbound_deny",
    "Indexed_nic_public_ip_reference_records_nic_attachment_without_pip_ip_configuration",
    "Materialize_emits_private_endpoint_edge_from_connections_json_without_flat_private_endpoint_id",
    "Parse_normalizes_next_hop_arm_id_with_trailing_slash",
    "CompareQuality_Analyze_treats_sql_with_approved_private_endpoint_as_public_network_disabled",
    "Expand_preserves_storage_encryption_services_object",
    "Build_public_ip_to_vmss_nic_association_strips_ip_configuration_suffix",
)

REQUIRED_SOURCE_FILES = (
    "ArchLucid.Core/AzureExtractor/AzureInventoryPublicIpAttachmentParentResolver.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryPublicIpReverseNicAttachmentResolver.cs",
    "ArchLucid.Core/AzureExtractor/AzureInventoryPrivateEndpointConnectionIdsReader.cs",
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