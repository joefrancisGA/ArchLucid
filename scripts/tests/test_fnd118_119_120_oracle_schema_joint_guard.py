#!/usr/bin/env python3
"""Joint schemaVersion guard for FND-118/119/120 portable JSON oracles."""

import json
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]

ORACLE_PATHS = [
    Path("tests/assurance/fnd118/scoped-absence-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-preview-oracle-cases.json"),
    Path("tests/assurance/fnd120/policy-evaluator-oracle-cases.json"),
]

SUPPORTED_VERSIONS = {1}


def assert_supported_schema(document: dict) -> None:
    version = document.get("schemaVersion")
    if version not in SUPPORTED_VERSIONS:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


class Fnd118119120OracleSchemaJointGuardTests(unittest.TestCase):
    def test_all_offline_oracle_files_pin_supported_schema_version(self) -> None:
        for relative in ORACLE_PATHS:
            path = REPO / relative
            self.assertTrue(path.is_file(), msg=f"missing oracle {relative}")
            document = json.loads(path.read_text(encoding="utf-8"))
            assert_supported_schema(document)

    def test_schema_bump_fails_negative_control(self) -> None:
        path = REPO / ORACLE_PATHS[0]
        document = json.loads(path.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99
        with self.assertRaises(AssertionError):
            assert_supported_schema(document)


if __name__ == "__main__":
    unittest.main()