"""FND-002 isolated JSON Schema contract fixtures.

Run: python -m unittest discover -s scripts/tests -p 'test_fnd002_contract.py'
Requires: pip install 'jsonschema[format]==4.23.0'
"""

from __future__ import annotations

import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker

ROOT = Path(__file__).resolve().parents[2]
CATALOG_PATH = ROOT / "schemas/cross-product/catalog.json"
CROSS_PRODUCT_ROOT = ROOT / "schemas/cross-product"


def load_catalog() -> list[dict]:
    catalog = json.loads(CATALOG_PATH.read_text(encoding="utf-8"))
    return catalog["contracts"]


def contract_dir(entry: dict) -> Path:
    return CROSS_PRODUCT_ROOT / entry["directory"]


class CrossProductCatalogTests(unittest.TestCase):
    def test_catalog_entries_resolve_to_schemas(self) -> None:
        self.assertTrue(CATALOG_PATH.is_file())
        for entry in load_catalog():
            schema_path = contract_dir(entry) / entry["schemaFile"]
            self.assertTrue(schema_path.is_file(), msg=str(schema_path))
            fixture_valid = contract_dir(entry) / "fixtures/valid.json"
            self.assertTrue(fixture_valid.is_file(), msg=str(fixture_valid))


class ContractFixtureTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.contracts = load_catalog()

    def validator_for(self, entry: dict) -> Draft202012Validator:
        schema_path = contract_dir(entry) / entry["schemaFile"]
        schema = json.loads(schema_path.read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        return Draft202012Validator(schema, format_checker=FormatChecker())

    def load_fixture(self, entry: dict, name: str) -> dict:
        path = contract_dir(entry) / "fixtures" / name
        return json.loads(path.read_text(encoding="utf-8"))

    def test_valid_fixtures(self) -> None:
        for entry in self.contracts:
            validator = self.validator_for(entry)
            payload = self.load_fixture(entry, "valid.json")
            errors = list(validator.iter_errors(payload))
            self.assertEqual(errors, [], msg=f"{entry['contract']}: {errors}")

    def test_missing_tenant_rejected(self) -> None:
        for entry in self.contracts:
            validator = self.validator_for(entry)
            payload = self.load_fixture(entry, "invalid-missing-tenant.json")
            self.assertTrue(
                list(validator.iter_errors(payload)),
                msg=entry["contract"],
            )

    def test_unknown_top_level_field_rejected(self) -> None:
        for entry in self.contracts:
            validator = self.validator_for(entry)
            payload = self.load_fixture(entry, "valid.json")
            payload["unapproved"] = True
            self.assertTrue(
                list(validator.iter_errors(payload)),
                msg=entry["contract"],
            )


class ArchitectureSnapshotPublishedExtras(unittest.TestCase):
    """Regression tests that predate the catalog-driven suite."""

    @classmethod
    def setUpClass(cls) -> None:
        directory = CROSS_PRODUCT_ROOT / "architecture-snapshot-published"
        schema = json.loads((directory / "1.0.0.schema.json").read_text(encoding="utf-8"))
        Draft202012Validator.check_schema(schema)
        cls.validator = Draft202012Validator(schema, format_checker=FormatChecker())
        cls.directory = directory

    def load(self, name: str) -> dict:
        return json.loads((self.directory / "fixtures" / name).read_text(encoding="utf-8"))

    def test_major_version_rejected(self) -> None:
        self.assertTrue(list(self.validator.iter_errors(self.load("invalid-major-version.json"))))

    def test_malformed_digest_rejected(self) -> None:
        payload = self.load("valid.json")
        payload["payload"]["contentDigest"] = "sha256:invalid"
        self.assertTrue(list(self.validator.iter_errors(payload)))

    def test_duplicate_evidence_references_are_rejected(self) -> None:
        payload = self.load("valid.json")
        payload["evidenceRefs"] = ["record-1", "record-2", "record-1"]
        error, = self.validator.iter_errors(payload)
        self.assertEqual(list(error.absolute_path), ["evidenceRefs"])
        self.assertEqual(error.validator, "uniqueItems")


if __name__ == "__main__":
    unittest.main()