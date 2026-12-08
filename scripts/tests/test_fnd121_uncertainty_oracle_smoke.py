#!/usr/bin/env python3
"""FND-121: uncertainty-oracle-cases.json schema smoke (ids, required expect keys)."""

import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from fnd_offline_oracle_schema_guard import (  # noqa: E402
    assert_supported_schema,
    load_oracle_document,
)


CASES_PATH = Path("tests/assurance/fnd121/uncertainty-oracle-cases.json")
REQUIRED_EXPECT_KEYS = {
    "verdict",
    "authorizesExecution",
    "recommendedActionIds",
    "searchComplete",
}


class Fnd121UncertaintyOracleSmokeTests(unittest.TestCase):
    def test_schema_and_unique_case_ids(self) -> None:
        document = load_oracle_document(CASES_PATH)
        assert_supported_schema(document)
        cases = document["cases"]
        self.assertIsInstance(cases, list)
        self.assertGreaterEqual(len(cases), 5)

        ids: set[str] = set()
        for case_row in cases:
            case_id = case_row["id"]
            self.assertIsInstance(case_id, str)
            self.assertTrue(case_id.strip())
            self.assertNotIn(case_id, ids, msg=f"Duplicate oracle id '{case_id}'")
            ids.add(case_id)

            self.assertIn("planning", case_row)
            self.assertIn("disruptionLimit", case_row["planning"])
            self.assertTrue("rollout" in case_row or "rollouts" in case_row)

            expect = case_row["expect"]
            for key in REQUIRED_EXPECT_KEYS:
                self.assertIn(key, expect, msg=f"Case '{case_id}' missing expect.{key}")

            self.assertFalse(expect["authorizesExecution"], msg=f"Case '{case_id}' must not authorize execution")

        self.assertEqual(len(ids), len(cases))

        paired_doc = Path("tests/assurance/fnd121/SQL_PAIRING.md").read_text(encoding="utf-8")
        for case_id in ids:
            self.assertIn(f"`{case_id}`", paired_doc, msg=f"SQL_PAIRING.md missing oracle id '{case_id}'")


if __name__ == "__main__":
    unittest.main()