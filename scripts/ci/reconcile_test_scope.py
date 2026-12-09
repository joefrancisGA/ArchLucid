#!/usr/bin/env python3
"""FND-167 — reconcile test inventories, TRX execution, and approved quarantines."""

from __future__ import annotations

import argparse
import json
from dataclasses import dataclass
from datetime import date
from fnmatch import fnmatch
from pathlib import Path

from fast_core_corset_inventory import verify_shard_manifest
from ui_unit_vitest_inventory import verify_shard_partition
from vstest_trx_summary import parse_trx_report

REPO_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_SCOPES = REPO_ROOT / "scripts" / "ci" / "test_runner_scopes.v1.json"
DEFAULT_QUARANTINES = REPO_ROOT / "scripts" / "ci" / "test_scope_quarantines.v1.json"


@dataclass(frozen=True)
class QuarantineRecord:
    quarantine_id: str
    scope_id: str | None
    test_pattern: str
    owner: str
    reason: str
    expires_on: date
    replacement_verification: str
    replacement_verified_on: date | None


@dataclass(frozen=True)
class ReconciliationReport:
    scope_id: str
    kind: str
    discovered: int
    executed: int
    passed: int
    failed: int
    skipped: int
    quarantined: int
    timed_out: int
    not_run: int
    findings: tuple[str, ...]


def _parse_date(value: str, field: str) -> date:
    try:
        return date.fromisoformat(value)
    except ValueError as error:
        raise ValueError(f"{field}: expected ISO date YYYY-MM-DD, got {value!r}") from error


def load_quarantines(path: Path, *, today: date | None = None) -> list[QuarantineRecord]:
    payload = json.loads(path.read_text(encoding="utf-8"))
    if payload.get("schemaVersion") != 1:
        raise ValueError("quarantines file must have schemaVersion 1")

    as_of = today or date.today()
    records: list[QuarantineRecord] = []
    for row in payload.get("quarantines", []):
        missing = [key for key in ("id", "testPattern", "owner", "reason", "expiresOn", "replacementVerification") if not row.get(key)]
        if missing:
            raise ValueError(f"quarantine {row.get('id', '?')}: missing {', '.join(missing)}")

        expires_on = _parse_date(row["expiresOn"], "expiresOn")
        if expires_on < as_of:
            raise ValueError(f"quarantine {row['id']}: expired on {expires_on.isoformat()}")

        verified_on = row.get("replacementVerifiedOn")
        records.append(
            QuarantineRecord(
                quarantine_id=row["id"],
                scope_id=row.get("scopeId"),
                test_pattern=row["testPattern"],
                owner=row["owner"],
                reason=row["reason"],
                expires_on=expires_on,
                replacement_verification=row["replacementVerification"],
                replacement_verified_on=_parse_date(verified_on, "replacementVerifiedOn") if verified_on else None,
            )
        )

    return records


def _is_quarantined(test_full_name: str, scope_id: str, quarantines: list[QuarantineRecord]) -> QuarantineRecord | None:
    for record in quarantines:
        if record.scope_id is not None and record.scope_id != scope_id:
            continue

        if fnmatch(test_full_name, record.test_pattern) or fnmatch(test_full_name.split(".")[-1], record.test_pattern):
            return record

    return None


def verify_inventories(scopes_path: Path) -> dict[str, object]:
    payload = json.loads(scopes_path.read_text(encoding="utf-8"))
    results: dict[str, object] = {"schemaVersion": payload.get("schemaVersion"), "inventories": {}}
    for scope in payload.get("scopes", []):
        scope_id = scope["id"]
        inventory = scope["inventory"]
        kind = inventory["kind"]
        manifest = REPO_ROOT / inventory["manifestPath"]
        if kind == "vitest_ui_unit_shards":
            results["inventories"][scope_id] = verify_shard_partition(manifest)
        elif kind == "dotnet_fast_core_shards":
            results["inventories"][scope_id] = verify_shard_manifest(manifest)
        else:
            raise ValueError(f"scope {scope_id}: unsupported inventory kind {kind!r}")

    return results


def reconcile_trx_policy(
    policy_id: str,
    trx_paths: dict[str, Path],
    *,
    scopes_path: Path,
    quarantines_path: Path,
    today: date | None = None,
) -> ReconciliationReport:
    payload = json.loads(scopes_path.read_text(encoding="utf-8"))
    policy = next((row for row in payload.get("trxPolicies", []) if row["id"] == policy_id), None)
    if policy is None:
        raise ValueError(f"unknown trx policy {policy_id!r}")

    groups = policy["groups"]
    if set(trx_paths) != set(groups):
        raise ValueError(f"expected TRX for groups {sorted(groups)}; got {sorted(trx_paths)}")

    quarantines = load_quarantines(quarantines_path, today=today)
    findings: list[str] = []
    discovered = 0
    executed = 0
    passed = 0
    failed = 0
    skipped = 0
    quarantined = 0
    timed_out = 0
    not_run = 0
    for group_id, group_spec in groups.items():
        summary = parse_trx_report(trx_paths[group_id])
        discovered += summary.discovered
        executed += summary.executed
        passed += summary.passed
        failed += summary.failed
        skipped += summary.skipped
        timed_out += summary.timed_out
        not_run += summary.not_run

        allowed_classes = set(group_spec["classes"])
        for outcome in summary.outcomes:
            if outcome.class_name and outcome.class_name not in allowed_classes:
                findings.append(f"{group_id}: unexpected class in results {outcome.class_name}")

            record = _is_quarantined(outcome.full_name, policy_id, quarantines)
            if record is not None and outcome.outcome != "Passed":
                quarantined += 1
                if record.replacement_verified_on is None:
                    findings.append(
                        f"{group_id}: quarantine {record.quarantine_id} lacks replacementVerifiedOn for {outcome.full_name}"
                    )
                continue

            if outcome.outcome not in ("Passed",):
                findings.append(f"{group_id}: {outcome.full_name} outcome={outcome.outcome}")

        for class_name in allowed_classes:
            class_count = sum(1 for row in summary.outcomes if row.class_name == class_name and row.outcome == "Passed")
            if class_count == 0:
                findings.append(f"{group_id}: no passed tests for required class {class_name}")

        for required in group_spec.get("requiredMethods", []):
            class_name = required["className"]
            method_name = required["methodName"]
            matched = [
                row
                for row in summary.outcomes
                if row.class_name == class_name
                and (row.method_name == method_name or row.full_name.endswith(method_name))
                and row.outcome == "Passed"
            ]
            if not matched:
                findings.append(f"{group_id}: required method not executed and passed: {class_name}.{method_name}")

    min_executed = int(policy.get("minExecuted", 1))
    if executed < min_executed:
        findings.append(f"executed {executed} < minExecuted {min_executed}")

    if executed == 0 and not policy.get("allowZeroDiscovered", False):
        findings.append("zero-test success: no tests executed")

    if findings:
        raise ValueError("; ".join(findings))

    return ReconciliationReport(
        scope_id=policy_id,
        kind="trx_policy",
        discovered=discovered,
        executed=executed,
        passed=passed,
        failed=failed,
        skipped=skipped,
        quarantined=quarantined,
        timed_out=timed_out,
        not_run=not_run,
        findings=tuple(),
    )


def reconcile_trx_file(
    scope_id: str,
    trx_path: Path,
    *,
    min_executed: int = 1,
    required_test_substrings: tuple[str, ...] = (),
    quarantines_path: Path = DEFAULT_QUARANTINES,
    today: date | None = None,
) -> ReconciliationReport:
    summary = parse_trx_report(trx_path)
    quarantines = load_quarantines(quarantines_path, today=today)
    findings: list[str] = []
    quarantined = 0

    if summary.executed < min_executed:
        findings.append(f"executed {summary.executed} < min_executed {min_executed}")

    if summary.zero_test_success:
        findings.append("zero-test success")

    for outcome in summary.outcomes:
        record = _is_quarantined(outcome.full_name, scope_id, quarantines)
        if record is not None and outcome.outcome != "Passed":
            quarantined += 1
            if record.replacement_verified_on is None:
                findings.append(
                    f"quarantine {record.quarantine_id} lacks replacementVerifiedOn for {outcome.full_name}"
                )

            continue

        if outcome.outcome != "Passed":
            findings.append(f"{outcome.full_name} outcome={outcome.outcome}")

    for needle in required_test_substrings:
        if not any(needle in row.full_name and row.outcome == "Passed" for row in summary.outcomes):
            findings.append(f"missing required passing test containing {needle!r}")

    if findings:
        raise ValueError("; ".join(findings))

    return ReconciliationReport(
        scope_id=scope_id,
        kind="trx_file",
        discovered=summary.discovered,
        executed=summary.executed,
        passed=summary.passed,
        failed=summary.failed,
        skipped=summary.skipped,
        quarantined=quarantined,
        timed_out=summary.timed_out,
        not_run=summary.not_run,
        findings=tuple(),
    )


def _print_report(report: ReconciliationReport) -> None:
    print(
        f"scope={report.scope_id} discovered={report.discovered} executed={report.executed} "
        f"passed={report.passed} failed={report.failed} skipped={report.skipped} "
        f"quarantined={report.quarantined} timed_out={report.timed_out} not_run={report.not_run}"
    )


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)

    inv = sub.add_parser("verify-inventories", help="Reconcile shard manifests against discovered test inventories")
    inv.add_argument("--scopes", type=Path, default=DEFAULT_SCOPES)

    trx = sub.add_parser("reconcile-trx", help="Reconcile one TRX file against execution expectations")
    trx.add_argument("--scope-id", required=True)
    trx.add_argument("--trx", type=Path, required=True)
    trx.add_argument("--min-executed", type=int, default=1)
    trx.add_argument("--required-substring", action="append", default=[])
    trx.add_argument("--quarantines", type=Path, default=DEFAULT_QUARANTINES)
    trx.add_argument("--as-of", type=str, default="", help="ISO date for quarantine expiry checks")

    policy = sub.add_parser("reconcile-trx-policy", help="Reconcile a registered multi-TRX policy from test_runner_scopes.v1.json")
    policy.add_argument("--policy-id", required=True)
    policy.add_argument("--scopes", type=Path, default=DEFAULT_SCOPES)
    policy.add_argument("--quarantines", type=Path, default=DEFAULT_QUARANTINES)
    policy.add_argument("--as-of", type=str, default="")
    for group in ("controller", "two-tenant", "persisted", "enabled"):
        policy.add_argument(f"--{group}", type=Path)

    args = parser.parse_args()
    as_of = _parse_date(args.as_of, "as-of") if getattr(args, "as_of", "") else None

    try:
        if args.command == "verify-inventories":
            payload = verify_inventories(args.scopes)
            print(json.dumps(payload, indent=2, sort_keys=True))
            return

        if args.command == "reconcile-trx":
            report = reconcile_trx_file(
                args.scope_id,
                args.trx,
                min_executed=args.min_executed,
                required_test_substrings=tuple(args.required_substring),
                quarantines_path=args.quarantines,
                today=as_of,
            )
            _print_report(report)
            return

        trx_paths = {
            key: getattr(args, key.replace("-", "_"))
            for key in ("controller", "two-tenant", "persisted", "enabled")
            if getattr(args, key.replace("-", "_"), None) is not None
        }
        report = reconcile_trx_policy(
            args.policy_id,
            trx_paths,
            scopes_path=args.scopes,
            quarantines_path=args.quarantines,
            today=as_of,
        )
        _print_report(report)
    except (OSError, ValueError, json.JSONDecodeError) as error:
        parser.exit(1, f"reconciliation failed: {error}\n")


if __name__ == "__main__":
    main()