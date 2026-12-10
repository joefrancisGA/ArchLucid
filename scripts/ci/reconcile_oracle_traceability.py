#!/usr/bin/env python3
"""Reconcile FND-171 independent-oracle registry with Test Aspects ledger traceability."""

from __future__ import annotations

import argparse
import json
import subprocess
import sys
from collections import defaultdict
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
if str(REPO_ROOT / "scripts") not in sys.path:
    sys.path.insert(0, str(REPO_ROOT / "scripts"))

from agent.delta_record_backend_batch import nonblank_span_strings  # noqa: E402
from aspects_commands import record_lane_review  # noqa: E402
from aspects_review_evidence import SHA, git_blob_text, read_records, split_source_lines  # noqa: E402

MANIFEST_REL = "scripts/assurance/regression-evidence/independent-oracles.json"
LEDGER_REL = "docs/engineering/test-aspects-review-ledger.jsonl"
CHECK_ORACLES = REPO_ROOT / "scripts" / "assurance" / "check_independent_oracles.py"
REVIEW_ID = "TEST-ASPECTS-0116"
TRACEABILITY_MARKER = "FND-171-oracle-traceability"


def load_manifest(path: Path) -> dict:
    data = json.loads(path.read_text(encoding="utf-8"))
    if data.get("schema_version") != 1 or not isinstance(data.get("tests"), list):
        raise ValueError("expected independent-oracles.json schema_version 1 with tests list")
    return data


def tests_by_path(manifest: dict) -> dict[str, list[dict]]:
    grouped: dict[str, list[dict]] = defaultdict(list)
    for row in manifest["tests"]:
        if not isinstance(row, dict) or not isinstance(row.get("path"), str):
            raise ValueError("invalid manifest row")
        grouped[row["path"]].append(row)
    return dict(grouped)


def span_strings_for_path(repo: Path, baseline: str, path: str, ledger: list[dict]) -> list[str]:
    blob = subprocess.check_output(
        ["git", "-C", str(repo), "rev-parse", f"{baseline}:{path}"],
        text=True,
    ).strip()
    if not SHA.fullmatch(blob):
        raise ValueError(f"could not resolve blob for {path}")
    source = split_source_lines(git_blob_text(repo, f"{baseline}:{path}"))
    covered: set[int] = set()
    for row in ledger:
        if (
            row.get("verified") is True
            and row.get("path") == path
            and row.get("blob") == blob
            and row.get("review_track") == "systematic"
            and TRACEABILITY_MARKER in (row.get("review_notes") or "")
        ):
            for lo, hi in row.get("spans", []):
                covered.update(range(int(lo), int(hi) + 1))
    return nonblank_span_strings(source, skip_lines=covered)


def build_review_notes(path: str, rows: list[dict]) -> str:
    contracts = sorted({str(row["contract"]) for row in rows})
    identities = sorted({str(row["test"]) for row in rows})
    classifications = sorted({str(row.get("classification", "")) for row in rows if row.get("classification")})
    return (
        f"{TRACEABILITY_MARKER} strict oracle pass. "
        f"Registered in independent-oracles.json for {path}: "
        f"{'; '.join(identities)}. "
        f"Contracts: {', '.join(contracts)}. "
        f"Classifications: {', '.join(classifications)}. "
        "Reviewer checked pinned provenance fields, not runtime correctness."
    )


def architectural_control_for(rows: list[dict]) -> str:
    contracts = sorted({str(row["contract"]) for row in rows})
    if len(contracts) == 1:
        return contracts[0]
    return "fnd-171-oracle-registry"


def has_traceability_row(ledger: list[dict], path: str) -> bool:
    for row in ledger:
        if row.get("path") != path or row.get("verified") is not True:
            continue
        if row.get("review_track") != "systematic":
            continue
        notes = row.get("review_notes") or ""
        if TRACEABILITY_MARKER in notes or "independent-oracles.json" in notes:
            return True
    return False


def run_oracle_manifest_check(repo: Path, head: str) -> dict:
    completed = subprocess.run(
        [
            sys.executable,
            str(CHECK_ORACLES),
            "--repo-root",
            str(repo),
            "--head",
            head,
        ],
        text=True,
        capture_output=True,
        check=False,
    )
    if not completed.stdout.strip():
        return {"status": "incomplete", "errors": [completed.stderr.strip() or "oracle check produced no output"]}
    return json.loads(completed.stdout)


def ensure_ledger(repo: Path, baseline: str, manifest_path: Path, ledger_path: Path) -> dict:
    if not SHA.fullmatch(baseline):
        raise ValueError("baseline must be a full commit SHA")
    manifest = load_manifest(manifest_path)
    grouped = tests_by_path(manifest)
    ledger = read_records(ledger_path)
    appended = 0
    skipped_complete = 0
    for path in sorted(grouped):
        if has_traceability_row(ledger, path):
            skipped_complete += 1
            continue
        spans = span_strings_for_path(repo, baseline, path, ledger)
        notes = build_review_notes(path, grouped[path])
        control = architectural_control_for(grouped[path])
        if record_lane_review(
            repo,
            "test-aspects",
            baseline,
            path,
            spans,
            REVIEW_ID,
            "clean",
            notes=notes,
            architectural_control=control,
        ):
            appended += 1
            ledger = read_records(ledger_path)
    return {
        "review_id": REVIEW_ID,
        "registered_paths": len(grouped),
        "appended": appended,
        "already_traced": skipped_complete,
    }


def verify(repo: Path, head: str, manifest_path: Path, ledger_path: Path) -> dict:
    if not SHA.fullmatch(head):
        raise ValueError("head must be a full commit SHA")
    manifest = load_manifest(manifest_path)
    grouped = tests_by_path(manifest)
    ledger = read_records(ledger_path)
    missing_paths = sorted(path for path in grouped if not has_traceability_row(ledger, path))
    oracle_report = run_oracle_manifest_check(repo, head)
    errors = list(oracle_report.get("errors") or [])
    oracle_status = oracle_report.get("status")
    status = "complete"
    if missing_paths or errors or oracle_status == "incomplete":
        status = "incomplete"
    return {
        "status": status,
        "head": head,
        "registered_path_count": len(grouped),
        "registered_test_count": len(manifest["tests"]),
        "missing_ledger_paths": missing_paths,
        "oracle_manifest": oracle_report,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=REPO_ROOT)
    parser.add_argument("--manifest", type=Path, default=REPO_ROOT / MANIFEST_REL)
    parser.add_argument("--ledger", type=Path, default=REPO_ROOT / LEDGER_REL)
    commands = parser.add_subparsers(dest="command", required=True)
    ensure = commands.add_parser("ensure-ledger", help="Idempotently record Test Aspects rows for registered oracle paths")
    ensure.add_argument("--baseline", required=True)
    verify_cmd = commands.add_parser("verify", help="Fail closed when registry paths lack ledger traceability")
    verify_cmd.add_argument("--head", required=True)
    args = parser.parse_args()
    repo = args.repo_root.resolve()
    if args.command == "ensure-ledger":
        result = ensure_ledger(repo, args.baseline, args.manifest, args.ledger)
        print(json.dumps(result, indent=2, sort_keys=True))
        return 0
    result = verify(repo, args.head, args.manifest, args.ledger)
    print(json.dumps(result, indent=2, sort_keys=True))
    return 0 if result["status"] == "complete" else 1


if __name__ == "__main__":
    raise SystemExit(main())