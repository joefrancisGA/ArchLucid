#!/usr/bin/env python3
"""FND-120: policy-evaluator-oracle-cases.json schema smoke aligned with C# harness expectations."""

import json
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd120/policy-evaluator-oracle-cases.json")


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class Fnd120PolicyOracleSmokeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_schema_and_cases_match_harness(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)
        self.assertIn("anchorUtc", document)
        self.assertIn("defaultScope", document)
        self.assertIn("serviceId", document)

        cases = document["cases"]
        self.assertIsInstance(cases, list)
        self.assertGreater(len(cases), 0)

        ids: set[str] = set()
        for case_row in cases:
            case_id = case_row["id"]
            self.assertIsInstance(case_id, str)
            self.assertTrue(case_id.strip())
            self.assertNotIn(case_id, ids, msg=f"Duplicate oracle id '{case_id}'")
            ids.add(case_id)

            self.assertIn("modeledScopeComplete", case_row)
            expect = case_row["expect"]
            self.assertIn("verdict", expect)
            self.assertIn("violatedRules", expect)
            self.assertIn("unknownRules", expect)

        self.assertEqual(len(ids), len(cases))


if __name__ == "__main__":
    unittest.main()