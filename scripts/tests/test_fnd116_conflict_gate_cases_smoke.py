#!/usr/bin/env python3
"""FND-116: conflict-gate-cases.json schema smoke + id union with print_fnd116_harness_evidence.py."""

import json
import subprocess
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd116/conflict-gate-cases.json")


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class Fnd116ConflictGateCasesSmokeTests(unittest.TestCase):
    def _assert_schema(self, document: object) -> None:
        _assert_schema(document)
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            self._assert_schema(document)

    def test_schema_and_ids_match_print_harness(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        self._assert_schema(document)
        self.assertIsInstance(document["cases"], list)
        self.assertGreater(len(document["cases"]), 0)

        ids: set[str] = set()
        allowed_kinds = {
            "secureNowSynthetic",
            "architectureFindingMergeConflict",
            "resolvedAcceptPrimaryMerge",
            "storageResourceCoverageConflict",
            "sealedHistoricalReplayConflict",
            "commitBlockingEngineFailureConflict",
            "historicalSnapshotRoundTrip",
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

        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/print_fnd116_harness_evidence.py",
                "--cases",
                str(CASES_PATH),
                "--workflow-sha",
                "smoke",
            ],
            check=True,
            capture_output=True,
            text=True,
        )

        for case_id in ids:
            self.assertIn(case_id, completed.stdout)

        self.assertEqual(len(ids), len(document["cases"]))


if __name__ == "__main__":
    unittest.main()