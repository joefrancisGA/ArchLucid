"""Shared schemaVersion guard for FND offline portable JSON oracles."""

from __future__ import annotations

import json
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]

OFFLINE_ORACLE_PATHS = [
    Path("tests/assurance/fnd118/scoped-absence-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-preview-oracle-cases.json"),
    Path("tests/assurance/fnd120/policy-evaluator-oracle-cases.json"),
    Path("tests/assurance/fnd121/uncertainty-oracle-cases.json"),
]

SUPPORTED_SCHEMA_VERSIONS = {1}


def load_oracle_document(relative: Path) -> dict:
    return json.loads((REPO / relative).read_text(encoding="utf-8"))


def assert_supported_schema(document: dict) -> None:
    version = document.get("schemaVersion")
    if version not in SUPPORTED_SCHEMA_VERSIONS:
        raise AssertionError(f"unsupported schemaVersion {version!r}")