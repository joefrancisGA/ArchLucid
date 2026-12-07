#!/usr/bin/env python3
"""Joint schemaVersion guard for FND-118–121 portable JSON oracles."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from fnd_offline_oracle_schema_guard import (  # noqa: E402
    OFFLINE_ORACLE_PATHS,
    REPO,
    assert_supported_schema,
    load_oracle_document,
)


class Fnd118121OracleSchemaJointGuardTests(unittest.TestCase):
    def test_all_offline_oracle_files_pin_supported_schema_version(self) -> None:
        for relative in OFFLINE_ORACLE_PATHS:
            path = REPO / relative
            self.assertTrue(path.is_file(), msg=f"missing oracle {relative}")
            document = load_oracle_document(relative)
            assert_supported_schema(document)

    def test_schema_bump_fails_negative_control(self) -> None:
        document = load_oracle_document(OFFLINE_ORACLE_PATHS[0])
        document["schemaVersion"] = 99
        with self.assertRaises(AssertionError):
            assert_supported_schema(document)


if __name__ == "__main__":
    unittest.main()