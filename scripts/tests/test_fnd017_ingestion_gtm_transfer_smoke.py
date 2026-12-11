#!/usr/bin/env python3
"""Smoke: FND-017 ingestion adapters transferred to GTM; conformance FND-017 stays engineering."""
from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
GTM = ROOT / "docs" / "go-to-market" / "GTM_BACKLOG.md"


class Fnd017IngestionGtmTransferSmokeTests(unittest.TestCase):
    def test_fnd017_ingestion_removed_from_active_low_table(self) -> None:
        backlog = BACKLOG.read_text(encoding="utf-8")
        low_section = re.search(
            r"#### 2\.0 foundations \(\d+\)\s*\n\n\| ID \|.*?(?=\n#### |\Z)",
            backlog,
            flags=re.DOTALL,
        )
        self.assertIsNotNone(low_section, "2.0 foundations Low table section missing")
        table = low_section.group(0).lower()
        self.assertNotIn("| fnd-017 |", table)
        self.assertIn("transferred fnd-017 ingestion adapters to gtm", backlog.lower())
        self.assertIn("g-ops-31", backlog.lower())
        self.assertIn("m-321", backlog.lower())
        self.assertIn("fnd017001", backlog.lower())

    def test_gtm_rows_g_ops_31_and_m_321(self) -> None:
        gtm = GTM.read_text(encoding="utf-8")
        self.assertIn("| G-OPS-31 |", gtm)
        self.assertIn("| **M-321** |", gtm)
        self.assertIn("FND017001", gtm)
        self.assertIn("golden-ZIP", gtm)


if __name__ == "__main__":
    unittest.main()