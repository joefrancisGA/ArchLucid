#!/usr/bin/env python3
"""FND-119: continuity-preview-oracle-cases.json schema smoke (preview reader contract)."""

import json
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd119/continuity-preview-oracle-cases.json")

ALLOWED_FIXTURE_KINDS = {
    "redundantNetworkAttachments",
    "identityAndNetworkRoute",
    "checkoutServiceCycle",
}

ALLOWED_ACTIONS = {
    "remove-primary-subnet",
    "remove-backup-subnet",
    "revoke-workload-grant",
    "remove-private-link",
}


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class Fnd119ContinuityPreviewOracleSmokeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_preview_cases_match_harness_shape(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)
        cases = document["cases"]
        self.assertIsInstance(cases, list)
        self.assertGreaterEqual(len(cases), 2)

        ids: set[str] = set()
        for case_row in cases:
            case_id = case_row["id"]
            self.assertNotIn(case_id, ids)
            ids.add(case_id)

            kind = case_row["fixture"]["kind"]
            self.assertIn(kind, ALLOWED_FIXTURE_KINDS)

            for action in case_row["actions"]:
                self.assertIn(action, ALLOWED_ACTIONS)

            expect = case_row["expect"]
            self.assertIn("coverageUnchanged", expect)


if __name__ == "__main__":
    unittest.main()