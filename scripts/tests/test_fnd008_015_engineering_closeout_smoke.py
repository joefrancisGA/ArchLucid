#!/usr/bin/env python3
"""Smoke: FND-008 through FND-015 schema closeout and ACTIVE backlog hygiene."""

from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ACTIVE = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CLOSEOUT = ROOT / "docs" / "assurance" / "FND008_015_SCHEMA_ENGINEERING_CLOSEOUT.md"
_ROW = re.compile(r"^\s*\|{1,2}\s*(FND-\d+)\s*\|", re.MULTILINE)

# kind, catalog path relative to schemas/, schema directory, ADR filename
RECORDS = (
    ("remediation.verification-outcome", "remediation", "0114-fnd-008-verification-outcome.md", "FND-008"),
    ("audit.defense-trace", "audit", "0115-fnd-009-audit-trace-correlation.md", "FND-009"),
    ("authorization.decision", "authorization", "0116-fnd-010-authorization-decision-envelope.md", "FND-010"),
    ("architecture.read-only-snapshot", "architecture", "0117-fnd-011-readonly-architecture-snapshot.md", "FND-011"),
    ("risk.exposure-semantics", "risk", "0118-fnd-012-risk-exposure-semantics.md", "FND-012"),
    ("aspects.measurement-ledger", "aspects", "0119-fnd-013-aspects-measurement-ledger.md", "FND-013"),
    ("operations.safe-dry-run", "operations", "0120-fnd-014-safe-dry-run.md", "FND-014"),
    ("operations.rollout-rollback", "operations", "0121-fnd-015-rollout-rollback.md", "FND-015"),
)


class Fnd008Through015SchemaCloseoutSmokeTests(unittest.TestCase):
    def test_accepted_adrs_catalogs_and_schemas(self) -> None:
        self.assertTrue(CLOSEOUT.is_file())

        for kind, folder, adr_name, _fnd in RECORDS:
            adr = ROOT / "docs" / "architecture" / "adrs" / adr_name
            self.assertTrue(adr.is_file(), msg=adr_name)
            self.assertIn("**Status:** Accepted", adr.read_text(encoding="utf-8"))
            catalog_path = ROOT / "schemas" / folder / "catalog.json"
            catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
            matches = [row for row in catalog["records"] if row["kind"] == kind]
            self.assertEqual(1, len(matches), msg=kind)
            schema = ROOT / "schemas" / folder / matches[0]["directory"] / matches[0]["schemaFile"]
            self.assertTrue(schema.is_file(), msg=str(schema))

    def test_active_rows_removed(self) -> None:
        active = ACTIVE.read_text(encoding="utf-8")
        self.assertIn("Closed FND-008 through FND-015", active)
        table_ids = set(_ROW.findall(active))

        for _kind, _folder, _adr, fnd in RECORDS:
            self.assertNotIn(fnd, table_ids)

<<<<<<< HEAD
        self.assertIn("FND-017", table_ids)
        self.assertNotIn("FND-016", table_ids)
        self.assertNotIn("FND-200", table_ids)
        self.assertIn("Closed FND-200 through FND-206", ACTIVE.read_text(encoding="utf-8"))
=======
        self.assertIn("FND-200", table_ids)
        self.assertIn("FND-017", table_ids)
        self.assertNotIn("FND-016", table_ids)
>>>>>>> origin/cursor/fnd016-topology-ontology-06ce


if __name__ == "__main__":
    unittest.main()
