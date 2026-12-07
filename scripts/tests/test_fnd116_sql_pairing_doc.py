#!/usr/bin/env python3
"""FND-116: SQL_PAIRING.md rows must reference existing harness types and tests."""

import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PAIRING = REPO / "tests/assurance/fnd116/SQL_PAIRING.md"
FOCUSED_SQL_CASES = REPO / "scripts/ci/focused-api-sql-cases.txt"


class Fnd116SqlPairingDocTests(unittest.TestCase):
    def test_pairing_doc_references_existing_sql_and_json_harnesses(self) -> None:
        text = PAIRING.read_text(encoding="utf-8")

        for harness in re.findall(r"`(Fnd116[A-Za-z0-9]+)`", text):
            matches = list(REPO.rglob(f"{harness}.cs"))
            self.assertTrue(matches, msg=f"Missing harness source for {harness}")

        for test_name in re.findall(r"`(Fnd116[A-Za-z0-9]+Tests\.[A-Za-z0-9_]+)`", text):
            class_name = test_name.split(".", 1)[0]
            matches = list(REPO.rglob(f"{class_name}.cs"))
            self.assertTrue(matches, msg=f"Missing SQL test class {class_name}")

        self.assertTrue(FOCUSED_SQL_CASES.is_file())
        focused = FOCUSED_SQL_CASES.read_text(encoding="utf-8")
        self.assertIn("Fnd116StorageConflictSqlIntegrationTests", focused)


if __name__ == "__main__":
    unittest.main()