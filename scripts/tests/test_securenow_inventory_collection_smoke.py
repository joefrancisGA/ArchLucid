"""Ratchet: SecureNow inventory collection regressions stay named in the repo."""

from __future__ import annotations

import re
import unittest
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]

REQUIRED_CSHARP_TEST_NAMES = (
    "CompareQuality_Analyze_detects_storage_encryption_mismatch_when_azure_inventory_nests_file_encryption_enabled_only",
    "Scale_set_nic_public_ip_cites_direct_nsg_inbound_deny",
    "Load_balancer_public_ip_attachment_recorded_from_ip_configuration_property",
    "Nat_gateway_public_ip_attachment_recorded_from_nat_gateway_property",
    "BuildZip_round_trips_service_bus_forward_target_names",
)

REQUIRED_SOURCE_FILES = (
    "ArchLucid.Core/AzureExtractor/AzureInventoryPublicIpAttachmentParentResolver.cs",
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