"""Shared schemaVersion guard for FND offline portable JSON oracles."""

from __future__ import annotations

import json
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]

OFFLINE_ORACLE_PATHS = [
    Path("tests/assurance/fnd193/ai-agent-exposure-regression-cases.json"),
    Path("tests/assurance/fnd118/scoped-absence-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-oracle-cases.json"),
    Path("tests/assurance/fnd119/continuity-preview-oracle-cases.json"),
    Path("tests/assurance/fnd120/policy-evaluator-oracle-cases.json"),
    Path("tests/assurance/fnd121/uncertainty-oracle-cases.json"),
]

FND122_OFFLINE_ORACLE_PATHS = [
    Path("tests/assurance/fnd122/rollback-readiness-negative-controls.json"),
    Path("tests/assurance/fnd122/rollback-readiness-evaluator-cases.json"),
    Path("tests/assurance/fnd122/operational-plan-preflight-oracle-cases.json"),
    Path("tests/assurance/fnd122/operational-plan-approval-scenarios.json"),
    Path("tests/assurance/fnd122/host-review-authority-defects.json"),
]

SUPPORTED_SCHEMA_VERSIONS = {1}


def load_oracle_document(relative: Path) -> dict:
    return json.loads((REPO / relative).read_text(encoding="utf-8"))


def assert_supported_schema(document: dict) -> None:
    version = document.get("schemaVersion")
    if version not in SUPPORTED_SCHEMA_VERSIONS:
        raise AssertionError(f"unsupported schemaVersion {version!r}")