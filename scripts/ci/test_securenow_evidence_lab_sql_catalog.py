"""Stdlib tests for scripts/securenow/evidence_lab_sql_catalog.py"""
from __future__ import annotations

import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

MODULE = Path(__file__).resolve().parents[1] / "securenow" / "evidence_lab_sql_catalog.py"
spec = importlib.util.spec_from_file_location("evidence_lab_sql_catalog", MODULE)
assert spec and spec.loader
catalog_cli = importlib.util.module_from_spec(spec)
spec.loader.exec_module(catalog_cli)


class EvidenceLabSqlCatalogTests(unittest.TestCase):
    def test_rejects_production_catalog_marker(self):
        report = catalog_cli.validate_template(
            "Server=localhost;Initial Catalog=ArchLucidProduction;Trusted_Connection=yes;"
        )
        self.assertFalse(report["ok"])
        self.assertTrue(report["violations"])

    def test_accepts_persistence_test_catalog(self):
        report = catalog_cli.validate_template(
            "Server=localhost;Initial Catalog=ArchLucidPersistenceTests;Trusted_Connection=yes;"
        )
        self.assertTrue(report["ok"])

    def test_accepts_master_template_for_disposable_provisioning(self):
        report = catalog_cli.validate_template("Server=localhost;Initial Catalog=master;User Id=sa;Password=x;")
        self.assertTrue(report["ok"])

    def test_validate_template_writes_json(self):
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "report.json"
            import os

            os.environ[catalog_cli.ENV_TEMPLATE] = (
                "Server=.;Database=ArchLucidPersistenceTests;Trusted_Connection=yes;"
            )
            self.addCleanup(os.environ.pop, catalog_cli.ENV_TEMPLATE, None)
            code = catalog_cli.cmd_validate_template(
                catalog_cli.build_parser().parse_args(
                    ["validate-template", "--json-out", str(out)]
                )
            )
            self.assertEqual(code, 0)
            payload = json.loads(out.read_text(encoding="utf-8"))
            self.assertEqual(payload["schema"], catalog_cli.SCHEMA)
            self.assertTrue(payload["ok"])


if __name__ == "__main__":
    unittest.main()