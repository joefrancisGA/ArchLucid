#!/usr/bin/env python3
"""Joint schemaVersion guard for FND-122 portable JSON oracles."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from fnd_offline_oracle_schema_guard import (  # noqa: E402
    FND122_OFFLINE_ORACLE_PATHS,
    REPO,
    assert_supported_schema,
    load_oracle_document,
)


class Fnd122OracleSchemaJointGuardTests(unittest.TestCase):
    def test_fnd122_json_fixtures_pin_supported_schema_version(self) -> None:
        for relative in FND122_OFFLINE_ORACLE_PATHS:
            path = REPO / relative
            self.assertTrue(path.is_file(), msg=f"missing oracle {relative}")
            document = load_oracle_document(relative)
            assert_supported_schema(document)


if __name__ == "__main__":
    unittest.main()