#!/usr/bin/env python3
"""FND-118: scoped-absence-oracle-cases.json schema smoke aligned with C# harness fixture kinds."""

import json
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd118/scoped-absence-oracle-cases.json")


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class Fnd118ScopedAbsenceOracleSmokeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_schema_and_fixture_kinds_match_harness(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)
        self.assertIsInstance(document["cases"], list)
        self.assertGreater(len(document["cases"]), 0)

        ids: set[str] = set()
        allowed_kinds = {
            "trustedAbsentCheck",
            "emptyGraphNoChecks",
            "checkEnvironmentMismatch",
            "conflictingDnsEdgeAndAbsentCheck",
            "secureNowOfflineReplayAbsentCheck",
            "secureNowOfflineReplayNoChecks",
        }

        for case_row in document["cases"]:
            case_id = case_row["id"]
            self.assertIsInstance(case_id, str)
            self.assertTrue(case_id.strip())
            self.assertNotIn(case_id, ids, msg=f"Duplicate oracle id '{case_id}'")
            ids.add(case_id)
            self.assertIn("fixture", case_row)
            self.assertIn("expect", case_row)
            kind = case_row["fixture"]["kind"]
            self.assertIn(kind, allowed_kinds, msg=f"Undocumented fixture kind '{kind}'")

        self.assertEqual(len(ids), len(document["cases"]))


if __name__ == "__main__":
    unittest.main()
