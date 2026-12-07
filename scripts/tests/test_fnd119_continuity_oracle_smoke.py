#!/usr/bin/env python3
"""FND-119: continuity-oracle-cases.json schema smoke aligned with C# harness kinds and actions."""

import json
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd119/continuity-oracle-cases.json")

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


class Fnd119ContinuityOracleSmokeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_schema_and_cases_match_harness(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)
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

            kind = case_row["fixture"]["kind"]
            self.assertIn(kind, ALLOWED_FIXTURE_KINDS, msg=f"Undocumented fixture kind '{kind}'")

            for action in case_row["actions"]:
                self.assertIn(action, ALLOWED_ACTIONS, msg=f"Undocumented action '{action}'")

            expect = case_row["expect"]
            self.assertIn("resultKind", expect)
            self.assertTrue(
                "serviceChange" in expect or "status" in expect,
                msg=f"Case '{case_id}' expect must pin serviceChange or status",
            )

        self.assertEqual(len(ids), len(cases))


if __name__ == "__main__":
    unittest.main()