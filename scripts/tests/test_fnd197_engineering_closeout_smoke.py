"""Smoke checks for FND-197 closeout artifacts."""
from __future__ import annotations

import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND197_ENGINEERING_CLOSEOUT.md"
CI_CHECK = ROOT / "scripts/ci/check_fnd197_product_line_catalog_split.sh"
SECURENOW_DDL = ROOT / "ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql"
MANIFEST = ROOT / "docs/architecture/data/product-line-catalog-securenow-tables.v1.json"


class Fnd197EngineeringCloseoutSmokeTests(unittest.TestCase):
    def test_closeout_and_artifacts_exist(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())
        self.assertTrue(CI_CHECK.is_file())
        self.assertTrue(SECURENOW_DDL.is_file())
        self.assertTrue(MANIFEST.is_file())


if __name__ == "__main__":
    unittest.main()