#!/usr/bin/env python3
"""Smoke: FND-194 forensic Reader GET budget policy constants are present in Core."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
POLICY = ROOT / "ArchLucid.Core/AzureExtractor/HostedAzureForensicArmReaderGetBudgetPolicy.cs"
WARNINGS = ROOT / "ArchLucid.Core/AzureExtractor/AzureInventoryForensicCompletenessWarningCodes.cs"


class Fnd194ForensicReaderGetBudgetSmokeTests(unittest.TestCase):
    def test_policy_and_subscription_warning_codes_exist(self) -> None:
        policy_text = POLICY.read_text(encoding="utf-8")
        self.assertIn("MaxReaderGetAttemptsPerCollection", policy_text)
        self.assertIn("MaxReaderGetAttemptsPerSubscription", policy_text)
        self.assertIn("2_000", policy_text)
        self.assertIn("500", policy_text)

        warnings_text = WARNINGS.read_text(encoding="utf-8")
        self.assertIn("ReaderGetSubscriptionBudgetExhaustedPrefix", warnings_text)


if __name__ == "__main__":
    unittest.main()