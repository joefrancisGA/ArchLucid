"""Verify retained Arc release evidence without dispatching or changing a baseline."""
import argparse
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

from verify_fresh_golden_trace_pair import read_json, verify as verify_fresh_pair


FRESH_CASE = (
    "ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests."
    "Fresh_golden_anchor_retains_both_decision_traces_for_comparison"
)
CONTRACT = (
    "ArchLucid.Application.Tests.GoldenCohort.GoldenCohortContractTests."
    "Cohort_json_exists_has_twenty_items_and_valid_sha_fields"
)
DRIFT = "ArchLucid.Api.Tests.GoldenCohortSimulatorDriftTests."
DRIFT_CASES = {
    DRIFT + "Simulator_create_seals_the_run_with_its_strengthened_knowledge_model",
    DRIFT + "Simulator_path_matches_locked_baseline_when_enabled",
}
PHASES = (
    "image-pull", "image-validation", "container-start", "sql-readiness",
    "loopback-binding", "catalog-create", "migration-439_AnalysisStageRecovery",
    "migration-440_AnalysisStageRecoveryHistory", "migration-441_AnalysisStageCoverageReason",
    "process-rehearsal", "complete",
)
PHASE = re.compile(r"rehearsal-phase=([a-zA-Z0-9_-]+)")
FAILURE = re.compile(r"rehearsal-failed-phase=([a-zA-Z0-9_-]+) exit=([1-9][0-9]{0,2})")
JOB_FAILURE = re.compile(r"##\[error\]Process completed with exit code ([1-9][0-9]{0,2})\.")
TIMESTAMP = re.compile(r"^\d{4}-\d{2}-\d{2}T[\d:.]+Z ")
SHA256 = re.compile(r"[a-fA-F0-9]{64}")
COMMIT_SHA = re.compile(r"[a-f0-9]{40}")


def restart_verdict(log):
    phases, phase_failure, generic_exit = [], None, None
    if log is None or not log.exists():
        return {"status": "missing"}
    for raw in log.read_text(encoding="utf-8-sig").splitlines():
        # The executed marker must be its own line, not an echoed shell command.
        line = TIMESTAMP.sub("", raw, count=1).strip()
        if match := PHASE.fullmatch(line):
            if phase_failure:
                return {"status": "invalid"}
            phases.append(match[1])
        elif match := FAILURE.fullmatch(line):
            if phase_failure or not phases or match[1] != phases[-1] or int(match[2]) > 255:
                return {"status": "invalid"}
            phase_failure = (match[1], int(match[2]))
        elif match := JOB_FAILURE.fullmatch(line):
            generic_exit = int(match[1])
    if tuple(phases) != PHASES[:len(phases)]:
        return {"status": "invalid"}
    if phase_failure:
        if phases[-1] == "complete" or generic_exit not in (None, phase_failure[1]):
            return {"status": "invalid"}
        return {"status": "failed", "phase": phase_failure[0], "exit": phase_failure[1]}
    if generic_exit is not None:
        return {"status": "unattributed_failure", "exit": generic_exit}
    if tuple(phases) == PHASES:
        return {"status": "passed"}
    return {"status": "incomplete" if phases else "missing"}


def trx_verdict(path, expected):
    try:
        rows = ET.parse(path).findall(".//{*}UnitTestResult")
        names = [row.attrib["testName"] for row in rows]
        if len(names) != len(expected) or set(names) != expected:
            return "invalid"
        outcomes = {row.attrib["outcome"] for row in rows}
        if outcomes == {"Passed"}:
            return "passed"
        if outcomes & {"Failed", "Error", "Timeout", "Aborted"}:
            return "failed"
        if outcomes <= {"Passed", "NotExecuted", "NotRunnable", "Skipped", "Inconclusive"}:
            return "not_passed"
        return "invalid"
    except FileNotFoundError:
        return "missing"
    except (OSError, ET.ParseError, KeyError):
        return "invalid"


def fresh_verdict(folder, checkout):
    try:
        summary = read_json((folder / "fresh-export/summary.json").read_bytes())
        if (summary["commit"] != checkout or type(summary["selected"]) is not int or summary["selected"] != 1
                or len(summary["cases"]) != 1 or summary["cases"][0]["case"] != FRESH_CASE):
            return "invalid"
        row = summary["cases"][0]
        if row["outcome"] != "passed":
            return "failed" if row["outcome"] in ("failed", "interrupted") else "not_passed"
        counts = summary["counts"]
        if (type(summary["unreported"]) is not int or summary["unreported"] != 0
                or counts != dict(passed=1, failed=0, skipped=0, interrupted=0)
                or any(type(count) is not int for count in counts.values())
                or type(row["exit_code"]) is not int or row["exit_code"] != 0 or summary.get("fixture_timeouts")
                or summary.get("fixture_setup_failure")):
            return "invalid"
    except FileNotFoundError:
        return "missing"
    except (OSError, ValueError, TypeError, KeyError):
        return "invalid"

    try:
        verify_fresh_pair(folder / "fresh-golden-traces")
    except (OSError, ValueError, TypeError, KeyError):
        return "invalid"
    return "passed"


def manifest_hashes(rows, key, locked=False):
    if not isinstance(rows, list) or len(rows) != 20:
        raise ValueError("expected the full 20-item cohort")
    hashes = {}
    for row in rows:
        item, digest = row["id"], row[key]
        if (not isinstance(item, str) or not item.strip() or item in hashes
                or not isinstance(digest, str) or not SHA256.fullmatch(digest)
                or (locked and digest == "0" * 64)):
            raise ValueError("invalid cohort ID or hash")
        hashes[item] = digest.lower()
    return hashes


def drift_verdict(folder, locked_cohort):
    status = trx_verdict(folder / "simulator-drift.trx", DRIFT_CASES)
    if status != "passed":
        return status
    try:
        baseline = read_json(locked_cohort.read_bytes())
        if not isinstance(baseline, dict) or baseline.get("schemaVersion") != 1:
            return "invalid"
        expected = manifest_hashes(baseline["items"], "expectedCommittedManifestSha256", locked=True)
        actuals = read_json((folder / "drift/golden-cohort-drift-actuals.json").read_bytes())
        actual = manifest_hashes(actuals, "committedManifestSha256")
    except (OSError, ValueError, TypeError, KeyError):
        return "invalid"
    if expected.keys() != actual.keys():
        return "invalid"
    return "passed" if expected == actual else "failed"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bundle", type=Path, help="Unpacked arc-api-release-evidence directory")
    parser.add_argument("--checkout", required=True, help="Exact job checkout SHA, not the target branch tip")
    parser.add_argument("--locked-cohort", type=Path, required=True, help="cohort.json from that checkout")
    parser.add_argument("--restart-log", type=Path, help="Raw text log for the disposable SQL rehearsal job")
    args = parser.parse_args()
    if not COMMIT_SHA.fullmatch(args.checkout):
        parser.error("--checkout requires a full lowercase Git commit SHA")
    try:
        restart = restart_verdict(args.restart_log)
    except (OSError, UnicodeError):
        restart = {"status": "invalid"}
    results = {
        "checkout": args.checkout,
        "disposable_sql_restart": restart,
        "fresh_golden_exports": fresh_verdict(args.bundle, args.checkout),
        "golden_json_contract": trx_verdict(args.bundle / "golden-contract.trx", {CONTRACT}),
        "golden_simulator_drift": drift_verdict(args.bundle, args.locked_cohort),
    }
    print(json.dumps(results, indent=2))
    return 0 if all(
        results[key] == "passed"
        for key in ("fresh_golden_exports", "golden_json_contract", "golden_simulator_drift")
    ) and restart["status"] == "passed" else 1


if __name__ == "__main__":
    raise SystemExit(main())
