"""Reference verification harness reports for security corrections (FND-034).

Models static/dynamic/regression/exploitability/rollback suites and a release
gate verdict. Does not execute production tests or mutate tenant workloads.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_HARNESS_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000340034")
_ROOT = Path(__file__).resolve().parents[2]
_MANAGER_MODULE = _ROOT / "scripts" / "integration" / "fnd033_change_conflict_concurrency_manager.py"

_REQUIRED_SUITE_KINDS = (
    "static_analysis",
    "dynamic_test",
    "regression_test",
    "exploitability_check",
    "rollback_test",
)


def _load_manager_module():
    spec = importlib.util.spec_from_file_location(
        "fnd033_change_conflict_concurrency_manager", _MANAGER_MODULE
    )
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def standard_suite_catalog() -> list[dict]:
    """Canonical FND-034 verification suite kinds (v1.0.0)."""
    return [
        {
            "suiteId": "suite:static-analysis",
            "suiteKind": "static_analysis",
            "title": "Static security correction checks",
        },
        {
            "suiteId": "suite:dynamic-test",
            "suiteKind": "dynamic_test",
            "title": "Dynamic validation of remediated controls",
        },
        {
            "suiteId": "suite:regression-test",
            "suiteKind": "regression_test",
            "title": "Regression coverage for corrected findings",
        },
        {
            "suiteId": "suite:exploitability-check",
            "suiteKind": "exploitability_check",
            "title": "Exploitability re-check against staged remediation",
        },
        {
            "suiteId": "suite:rollback-test",
            "suiteKind": "rollback_test",
            "title": "Rollback drill for reversible remediation",
        },
    ]


def summarize_harness_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-034 document."""
    if not isinstance(document, dict):
        raise ValueError("Harness document is required")

    suites = document.get("verificationSuites") or []

    return {
        "suiteCount": len(suites),
        "passedCount": sum(1 for row in suites if isinstance(row, dict) and row.get("status") == "passed"),
        "failedCount": sum(1 for row in suites if isinstance(row, dict) and row.get("status") == "failed"),
        "blockedCount": sum(1 for row in suites if isinstance(row, dict) and row.get("status") == "blocked"),
        "skippedCount": sum(1 for row in suites if isinstance(row, dict) and row.get("status") == "skipped"),
    }


def _manager_has_blocking_conflicts(manager_document: dict | None) -> bool:
    if manager_document is None:
        return False

    findings = manager_document.get("conflictFindings") or []

    return any(
        isinstance(row, dict)
        and row.get("severity") == "high"
        and row.get("conflictKind") in {"concurrent_edit", "stale_baseline"}
        for row in findings
    )


def resolve_suite_status(
    suite_kind: str,
    *,
    manager_document: dict | None,
    offline_fixture: bool,
) -> tuple[str, list[str], int]:
    """Resolve one suite status under offline harness rules."""
    if suite_kind not in _REQUIRED_SUITE_KINDS:
        raise ValueError("Unsupported suite kind: %s" % suite_kind)

    if offline_fixture and suite_kind in {"static_analysis", "dynamic_test", "regression_test"}:
        return "passed", [], 0

    if offline_fixture and suite_kind == "rollback_test":
        return "passed", [], 0

    if suite_kind == "exploitability_check" and _manager_has_blocking_conflicts(manager_document):
        return "blocked", ["unresolved_change_conflicts"], 0

    if offline_fixture:
        return "passed", [], 0

    return "skipped", ["harness_not_executed"], 0


def derive_release_gate_verdict(verification_suites: list[dict]) -> dict:
    """Compute release gate verdict from suite statuses."""
    blocking_ids = [
        row["suiteId"]
        for row in verification_suites
        if isinstance(row, dict) and row.get("status") in {"failed", "blocked"}
    ]

    if blocking_ids:
        return {
            "verdict": "blocked",
            "blockingSuiteIds": blocking_ids,
            "rationale": "One or more required verification suites failed or are blocked.",
        }

    skipped = [
        row["suiteId"] for row in verification_suites if isinstance(row, dict) and row.get("status") == "skipped"
    ]

    if skipped:
        return {
            "verdict": "needs_review",
            "blockingSuiteIds": [],
            "rationale": "All executed suites passed; skipped suites require owner review.",
        }

    return {
        "verdict": "ready",
        "blockingSuiteIds": [],
        "rationale": "All required verification suites passed in the offline harness envelope.",
    }


def enrich_verification_harness(document: dict, *, manager_document: dict | None = None) -> dict:
    """Evaluate suite statuses and release gate for a harness document."""
    if not isinstance(document, dict):
        raise ValueError("Harness document is required")

    enriched = dict(document)
    catalog = standard_suite_catalog()
    offline_fixture = "offline_fixture_verification_harness" in (enriched.get("warnings") or [])
    suites: list[dict] = []

    for template in catalog:
        status, blocked_reasons, finding_count = resolve_suite_status(
            template["suiteKind"],
            manager_document=manager_document,
            offline_fixture=offline_fixture,
        )
        suite_row = {
            "suiteId": template["suiteId"],
            "suiteKind": template["suiteKind"],
            "title": template["title"],
            "status": status,
            "findingCount": finding_count,
        }

        if blocked_reasons:
            suite_row["blockedReasons"] = blocked_reasons

        if offline_fixture:
            suite_row["evidenceRef"] = "evidence:offline-fixture:%s" % template["suiteKind"]

        suites.append(suite_row)

    enriched["verificationSuites"] = suites
    enriched["releaseGateVerdict"] = derive_release_gate_verdict(suites)
    enriched["summary"] = summarize_harness_document(enriched)
    enriched["offlineHarnessOnly"] = True

    return enriched


def build_verification_harness_security_corrections_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    manager_document_id: str | None = None,
    controller_document_id: str | None = None,
    harness_document_id: str | None = None,
    warnings: list[str] | None = None,
    manager_document: dict | None = None,
) -> dict:
    """Assemble a read-only FND-034 verification harness document."""
    warnings = warnings or []
    document_id = harness_document_id or str(
        uuid.uuid5(_HARNESS_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "harnessDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "verificationSuites": [],
        "releaseGateVerdict": {
            "verdict": "blocked",
            "blockingSuiteIds": [],
            "rationale": "pending evaluation",
        },
        "summary": {
            "suiteCount": 0,
            "passedCount": 0,
            "failedCount": 0,
            "blockedCount": 0,
            "skippedCount": 0,
        },
        "offlineHarnessOnly": True,
        "warnings": warnings,
    }

    if manager_document_id:
        document["managerDocumentId"] = manager_document_id

    if controller_document_id:
        document["controllerDocumentId"] = controller_document_id

    return enrich_verification_harness(document, manager_document=manager_document)


def build_sample_offline_fixture_verification_harness(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture harness tied to FND-033 conflict manager sample."""
    manager_mod = _load_manager_module()
    manager_document = manager_mod.build_sample_offline_fixture_conflict_manager(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    warnings = ["offline_fixture_verification_harness"]

    if manager_document.get("summary", {}).get("concurrentEditCount", 0) > 0:
        warnings.append("exploitability_blocked_by_concurrent_edits")

    return build_verification_harness_security_corrections_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        manager_document_id=manager_document["managerDocumentId"],
        controller_document_id=manager_document.get("controllerDocumentId"),
        warnings=warnings,
        manager_document=manager_document,
    )