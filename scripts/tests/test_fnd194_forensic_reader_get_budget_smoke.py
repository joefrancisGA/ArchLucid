#!/usr/bin/env python3
"""Smoke: FND-194 forensic Reader GET budget policy constants are present in Core."""
from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
POLICY = ROOT / "ArchLucid.Core/AzureExtractor/HostedAzureForensicArmReaderGetBudgetPolicy.cs"
WARNINGS = ROOT / "ArchLucid.Core/AzureExtractor/AzureInventoryForensicCompletenessWarningCodes.cs"
ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd194-forensic-get-budget-oracle-case.json"
TRUNCATION_CASES = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd194-list-truncation-heuristic-cases.json"
TRUNCATION_HEURISTICS = (
    ROOT / "ArchLucid.Integrations.AzureExtractor" / "HostedAzureArmListDocumentTypeTruncationHeuristics.cs"
)
PACKAGE_SIZE_ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd194-package-byte-size-oracle-case.json"
GOLDEN_ZIP_ORACLE = ROOT / "tests" / "assurance" / "inventory-floor" / "fnd194-golden-forensic-zip-roundtrip-case.json"
PACKAGE_GUARDRAILS = ROOT / "ArchLucid.Core/AzureExtractor/HostedAzureExtractorPackageSizeGuardrails.cs"


class Fnd194ForensicReaderGetBudgetSmokeTests(unittest.TestCase):
    def test_policy_and_subscription_warning_codes_exist(self) -> None:
        policy_text = POLICY.read_text(encoding="utf-8")
        self.assertIn("MaxReaderGetAttemptsPerCollection", policy_text)
        self.assertIn("MaxReaderGetAttemptsPerSubscription", policy_text)
        self.assertIn("2_000", policy_text)
        self.assertIn("500", policy_text)

        warnings_text = WARNINGS.read_text(encoding="utf-8")
        self.assertIn("ReaderGetSubscriptionBudgetExhaustedPrefix", warnings_text)

    def test_budget_oracle_case_matches_policy_and_warning_codes(self) -> None:
        self.assertTrue(ORACLE.is_file())
        case = json.loads(ORACLE.read_text(encoding="utf-8"))
        self.assertEqual(case.get("schemaVersion"), 1)
        self.assertEqual(case.get("maxReaderGetAttemptsPerCollection"), 2000)
        self.assertEqual(case.get("maxReaderGetAttemptsPerSubscription"), 500)

        codes = case.get("warningCodes", {})
        warnings_text = WARNINGS.read_text(encoding="utf-8")
        self.assertIn(codes.get("collectionBudgetExhausted", ""), warnings_text)
        self.assertIn(codes.get("subscriptionBudgetExhaustedPrefix", ""), warnings_text)

    def test_list_truncation_heuristic_assurance_stub_exists(self) -> None:
        self.assertTrue(TRUNCATION_CASES.is_file())
        payload = json.loads(TRUNCATION_CASES.read_text(encoding="utf-8"))
        self.assertEqual(payload.get("schemaVersion"), 1)
        types = payload.get("resourceTypes", [])
        self.assertIn("Microsoft.Network/routeTables", types)
        self.assertTrue(TRUNCATION_HEURISTICS.is_file())
        heuristics_text = TRUNCATION_HEURISTICS.read_text(encoding="utf-8")
        self.assertIn("RouteTableListPayloadLooksTruncated", heuristics_text)

    def test_package_byte_size_and_golden_zip_oracles_exist(self) -> None:
        self.assertTrue(PACKAGE_SIZE_ORACLE.is_file())
        package_case = json.loads(PACKAGE_SIZE_ORACLE.read_text(encoding="utf-8"))
        self.assertEqual(package_case.get("largePackageWarningBytes"), 48 * 1024 * 1024)

        guardrails_text = PACKAGE_GUARDRAILS.read_text(encoding="utf-8")
        self.assertIn("48 * 1024 * 1024", guardrails_text)

        self.assertTrue(GOLDEN_ZIP_ORACLE.is_file())
        golden = json.loads(GOLDEN_ZIP_ORACLE.read_text(encoding="utf-8"))
        self.assertIn("arm-resource-documents.json", golden.get("expectZipEntries", []))


if __name__ == "__main__":
    unittest.main()