#!/usr/bin/env python3
"""Run each named API SQL contract in a separate Release testhost."""
import argparse
import json
import os
from pathlib import Path
import re
import signal
import subprocess
import sys
from tempfile import NamedTemporaryFile
import time
import xml.etree.ElementTree as et

ROOT = Path(__file__).resolve().parents[2]
TEST_PROJECT = "ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj"
CASE_NAME = re.compile(r"ArchLucid\.Api\.Tests\.[A-Za-z0-9_.]+")
INVENTORY_CASE = ("ArchLucid.Api.Tests.AuthorityPipelineCommittedInventorySqlIntegrationTests."
                  "Repeat_finalize_rejects_a_corrupt_persisted_inventory_hash")
INVENTORY_STAGE_MARKER = "ARCHLUCID_SQL_INVENTORY_STAGE "
INVENTORY_STAGES = {
    "bootstrap", "create-review", "initial-finalize", "control-repeat-finalize",
    "prepare-fixture", "repeat-finalize", "cleanup",
}
INVENTORY_HTTP_STATUS_EXPECTED = {"initial-status": "2xx", "control-repeat-status": "2xx", "repeat-status": 409}
FREE_PREVIEW_CASE = ("ArchLucid.Api.Tests.OperationalSecurity.SecureNowPublicIpAssessmentHttpTests."
                     "Explicit_free_grant_allows_only_the_SecureNow_read_and_does_not_unlock_premium_paths")
TENANT_DOWNLOAD_CASE = ("ArchLucid.Api.Tests.Security.AuditExportTenantIsolationIntegrationTests."
                        "Copying_sealed_review_download_links_cannot_cross_tenant_scope")
SAME_TENANT_CACHE_CASE = ("ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests."
                          "Same_tenant_other_project_cannot_read_replay_or_export_a_warm_snapshot")
RESTART_PARITY_CASE = ("ArchLucid.Api.Tests.PreSealFindingConflictSqlIntegrationTests."
                       "Same_pins_reuse_sql_checkpoints_and_publish_like_clean_after_interruption")
GOLDEN_DESIGN_CASE = ("ArchLucid.Api.Tests.AuthorityGoldenCohortEvidenceTests."
                      "Golden_brief_commits_requested_target_platforms_without_observed_inventory")
FULL_WORKER_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                    "Actual_worker_restarts_from_a_durable_secure_now_checkpoint")
DEPENDENCY_WORKER_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                          "Actual_worker_restarts_and_reuses_verified_secure_now_paths")
EQUIVALENCE_WORKER_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                           "Actual_worker_checks_negative_reuse_against_independent_full_captures")
FND125_PARITY_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                      "Actual_worker_compares_journaled_removal_with_full_recomputation")
FND125_MISMATCH_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                        "Actual_worker_publishes_full_receipt_despite_relationship_removal_shadow_mismatch")
SECURENOW_WORKER_CASES = {FULL_WORKER_CASE, DEPENDENCY_WORKER_CASE}
AUTHORITY_WORKER_CASE = ("ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests."
                         "Actual_worker_keeps_required_failure_unsealed_and_publishes_complete_control_once")
FULL_WORKER_PROGRESS_MARKER = "ARCHLUCID_SQL_WORKER_PROGRESS "
FULL_WORKER_MILESTONES = ("host-lease-acquired", "job-reclaimed", "checkpoint-reused")
NATURAL_LEASE_MILESTONES = tuple(
    f"natural-{signal}-{phase}"
    for phase in ("before-start", "after-stop")
    for signal in ("lease-active", "lease-expired", "lease-unavailable",
                   "job-listed", "job-not-listed", "job-unavailable")
)
BOUNDARY_MARKER = "ARCHLUCID_SQL_BOUNDARY "
FREE_PREVIEW_NOT_FOUND = {
    f"{endpoint}-{reason}"
    for endpoint in ("assessment", "diagram")
    for reason in ("wrong-product", "foreign-tenant", "foreign-workspace", "foreign-project", "missing", "revoked")
} | {"assessment-ungranted-invalid-page"}
BOUNDARY_STATUS = {
    RESTART_PARITY_CASE: {},
    GOLDEN_DESIGN_CASE: {},
    FREE_PREVIEW_CASE: {
        "assessment-granted": 200, "diagram-granted": 200, "diagram-invalid-mode": 400,
        "assessment-granted-invalid-page": 400, "premium-specialized-diagram": 403,
        "premium-report": 403, "premium-remediation": 403,
    } | dict.fromkeys(FREE_PREVIEW_NOT_FOUND, 404),
    FULL_WORKER_CASE: {},
    DEPENDENCY_WORKER_CASE: {},
    EQUIVALENCE_WORKER_CASE: {},
    FND125_PARITY_CASE: {},
    FND125_MISMATCH_CASE: {},
    AUTHORITY_WORKER_CASE: {"authority-required-admission": 202, "authority-control-admission": 202},
    TENANT_DOWNLOAD_CASE: {"docx-owner": 200, "packet-owner": 200, "docx-foreign": 404, "packet-foreign": 404},
    SAME_TENANT_CACHE_CASE: {
        "scope-owner-read": 200, "scope-owner-replay": 200, "scope-owner-export": 200,
        "scope-owner-career-zip-held": 409,
        "scope-other-create": 201, "scope-other-own-read": 200,
        "scope-other-read-denied": 404, "scope-other-replay-denied": 404, "scope-other-export-denied": 404,
        "scope-other-career-zip-denied": 404,
    },
}
SECURENOW_RESTART_STAGES = {
    "fixture-bootstrap", "fixture-materialization", "job-admission", "first-worker-checkpoint",
    "hard-stop", "replacement-worker-recovery", "durability-and-fencing",
}
FND125_WORKER_STAGES = {"fnd125-fixture-bootstrap", "fnd125-baseline-full", "fnd125-independent-full-control"}
BOUNDARY_CHECKS = {
    RESTART_PARITY_CASE: {
        f"{phase}-{state}"
        for phase in ("restart-clean", "restart-resumed")
        for state in ("outbox-terminal", "outbox-processed", "outbox-dead-lettered", "outbox-missing-delivery",
                      "outbox-waiting-admission-pins", "outbox-waiting-evidence-bundle", "outbox-retry-error-recorded",
                      "outbox-leased", "outbox-not-claimed", "outbox-pending", "outbox-not-read", "outbox-query-error",
                      "manifest-row", "finalize-readback")
    },
    GOLDEN_DESIGN_CASE: {
        "design-bootstrap", "design-guided-workspace", "design-request-seals", "design-no-observed-inventory",
        "design-commit-readback", "design-both-platforms", "design-app-platform-only", "design-sql-only",
        "design-neither-platform", "design-read-pinned-input-model", "design-no-readable-pinned-model",
        "design-required-capabilities-not-in-pinned-model", "design-requirements-retained-no-target-topology",
        "design-topology-present-required-platforms-missing",
    },
    AUTHORITY_WORKER_CASE: {
        "authority-fixture-bootstrap", "authority-install-publish-barrier", "authority-first-worker-checkpoint",
        "authority-seed-typed-inventory", "authority-before-stop-known-finding",
        "authority-hard-stop", "authority-killed-rollback", "authority-read-checkpoint", "authority-read-checkpoint-snapshot",
        "authority-checkpoint-storage", "authority-checkpoint-run-link", "authority-checkpoint-repository-read",
        "authority-checkpoint-repository-projection", "authority-checkpoint-engine-baseline",
        "authority-checkpoint-findings-baseline", "authority-install-partial-fixture",
        "authority-replacement-worker", "authority-required-rejection-reason", "authority-required-unsealed",
        "authority-control-publication", "authority-control-seal", "authority-control-redelivery",
        "authority-control-redelivery-fence",
    },
    FULL_WORKER_CASE: SECURENOW_RESTART_STAGES,
    DEPENDENCY_WORKER_CASE: SECURENOW_RESTART_STAGES | {
        "dependency-dead-owner-lease", "dependency-pending-discovery",
        "versioned-source-receipt", "identical-capture-reuse", "verified-path-lineage",
    },
    EQUIVALENCE_WORKER_CASE: {
        "equivalence-fixture-bootstrap", "equivalence-private-full", "equivalence-exposure-added",
        "equivalence-exposure-full-control", "equivalence-exposure-removed",
        "equivalence-identity-changed", "equivalence-incomplete-matching-hash",
    },
    FND125_PARITY_CASE: FND125_WORKER_STAGES | {"fnd125-shadow-parity"},
    FND125_MISMATCH_CASE: FND125_WORKER_STAGES | {"fnd125-shadow-mismatch"},
    FREE_PREVIEW_CASE: {"host-start", "assessment-payload", "diagram-download", "no-extra-evidence-reads"}
    | {f"{stage}-problem" for stage in FREE_PREVIEW_NOT_FOUND},
    TENANT_DOWNLOAD_CASE: {"seed-sealed-review", "docx-payload", "packet-payload", "docx-foreign-problem", "packet-foreign-problem"},
    SAME_TENANT_CACHE_CASE: {
        "scope-host-start", "scope-seed-evidence", "scope-owner-read-payload", "scope-owner-replay-payload",
        "scope-owner-export-payload", "scope-owner-career-zip-problem", "scope-seed-other-project",
        "scope-other-run-ownership", "scope-owner-warm-cache",
        "scope-other-read-denied-payload", "scope-other-replay-denied-payload", "scope-other-export-denied-payload",
        "scope-other-career-zip-denied-payload",
    },
}
FINAL_OUTCOMES = ("passed", "failed", "skipped", "interrupted")
LINUX_PROCESS_GROUPS = sys.platform == "linux"
PROCESS_DRAIN_SECONDS = 2
FIXTURE_PHASES = ("setup", "cleanup")
FIXTURE_CLEANUP_OUTCOMES = ("already-absent", "still-present", "unverified")
FIXTURE_SETUP_FAILURES = (
    "image-pull-failed", "image-inspect-failed", "image-digest-mismatch", "fixture-initialization-failed",
    "container-start-failed", "readiness-check-failed", "server-exited", "readiness-exhausted",
    "sql-configuration-failed", "port-lookup-failed", "invalid-port-binding",
)


class Cancellation:
    def __init__(self):
        self.signum = None

    def request(self, signum, _frame):
        # Do not raise from a handler. A signal can arrive before Popen returns,
        # or while the runner is installing an atomic checkpoint.
        if self.signum is None:
            self.signum = signum

    @property
    def exit_code(self):
        return None if self.signum is None else 128 + self.signum


def stdout_markers(result, marker):
    # VSTest captures ITestOutputHelper in StdOut. Never read raw assertion messages.
    for stdout in result.findall("./{*}Output/{*}StdOut"):
        for line in (stdout.text or "").splitlines():
            line = line.strip()
            if line.startswith(marker):
                yield line[len(marker):].split()


def inventory_failure(result):
    report = {"stage": "not-reported"}
    for fields in stdout_markers(result, INVENTORY_STAGE_MARKER):
        if len(fields) == 1 and fields[0] in INVENTORY_STAGES:
            report = {"stage": fields[0]}
        elif len(fields) == 2:
            stage, value = fields
            if stage in INVENTORY_HTTP_STATUS_EXPECTED and re.fullmatch(r"[1-5][0-9]{2}", value):
                report = {"stage": stage, "expected": INVENTORY_HTTP_STATUS_EXPECTED[stage], "actual": int(value)}
            elif stage == "fixture-row-count" and re.fullmatch(r"-1|[0-9]{1,6}", value):
                report = {"stage": stage, "expected": 1, "actual": int(value)}
    return report


GOLDEN_PROPOSAL_SIGNALS = {"design-no-persisted-topology-result", "design-persisted-proposal-both",
                           "design-persisted-proposal-app-only", "design-persisted-proposal-sql-only",
                           "design-persisted-result-no-requested-platforms"}


def boundary_failure(result, name):
    report = {"stage": "not-reported"}
    proposal = None
    for fields in stdout_markers(result, BOUNDARY_MARKER):
        if name == GOLDEN_DESIGN_CASE and len(fields) == 1 and fields[0] in GOLDEN_PROPOSAL_SIGNALS:
            proposal = fields[0]
            continue
        if len(fields) == 1 and (fields[0] in BOUNDARY_CHECKS[name] or fields[0] in BOUNDARY_STATUS[name]):
            report = {"stage": fields[0]}
        elif len(fields) == 2:
            stage, value = fields
            if stage in BOUNDARY_STATUS[name] and re.fullmatch(r"[1-5][0-9]{2}", value):
                report = {"stage": stage, "expected": BOUNDARY_STATUS[name][stage], "actual": int(value)}
    if proposal is not None:
        report["proposal"] = proposal
    return report


def read_result(trx, name, code, timed_out, *, recovery_progress=None):
    if timed_out:
        return "interrupted", None, "watchdog-timeout"
    try:
        results = et.parse(trx).findall(".//{*}UnitTestResult")
    except FileNotFoundError:
        return "interrupted", None, "missing-result"
    except (et.ParseError, LookupError, OSError, ValueError):
        return "interrupted", None, "invalid-result"
    if len(results) != 1 or results[0].get("testName") != name:
        return "interrupted", None, "invalid-result"
    recorded = results[0].get("outcome")
    if (recovery_progress is not None and name in SECURENOW_WORKER_CASES
            and (recorded == "Failed" or (recorded == "Passed" and code == 0))):
        observed = {fields[0] for fields in stdout_markers(results[0], FULL_WORKER_PROGRESS_MARKER) if len(fields) == 1}
        allowed = FULL_WORKER_MILESTONES
        if name == FULL_WORKER_CASE:
            allowed += NATURAL_LEASE_MILESTONES
        recovery_progress.extend(milestone for milestone in allowed if milestone in observed)
    if recorded == "Passed" and code == 0:
        return "passed", None, None
    if recorded in ("NotExecuted", "Skipped"):
        return "skipped", None, None
    if recorded == "Failed":
        failure = None
        if name == INVENTORY_CASE:
            failure = inventory_failure(results[0])
        elif name in BOUNDARY_STATUS:
            failure = boundary_failure(results[0], name)
        return "failed", failure, None
    return "interrupted", None, "invalid-result"


def stop_test_tree(child):
    if os.name == "posix":
        try:
            os.killpg(child.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
    elif child.poll() is None:
        result = subprocess.run(["taskkill", "/F", "/T", "/PID", str(child.pid)], check=False)
        if result.returncode and child.poll() is None:
            child.kill()
    child.wait()


def wait_for_test_exit(child, timeout, cancellation):
    deadline = time.monotonic() + timeout
    while cancellation.signum is None:
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            return None, True
        if LINUX_PROCESS_GROUPS:
            # Don't reap the session leader yet. Holding its PID prevents reuse
            # of the process group ID while we verify or drain the group.
            info = os.waitid(os.P_PID, child.pid, os.WEXITED | os.WNOHANG | os.WNOWAIT)
            if info is not None:
                return info.si_status if info.si_code == os.CLD_EXITED else -info.si_status, False
            time.sleep(min(remaining, 0.05))
        else:
            try:
                return child.wait(timeout=min(remaining, 0.2)), False
            except subprocess.TimeoutExpired:
                continue
    return None, False


def linux_group_has_live_members(group):
    for entry in Path("/proc").iterdir():
        if not entry.name.isdecimal():
            continue
        try:
            raw = (entry / "stat").read_bytes()
        except (FileNotFoundError, ProcessLookupError):
            continue
        # The parenthesized command may contain spaces or parentheses.
        fields = raw.rsplit(b") ", 1)[1].split()
        if int(fields[2]) == group and fields[0] not in (b"Z", b"X", b"x"):
            return True
    return False


def drain_exited_linux_group(group):
    deadline = time.monotonic() + PROCESS_DRAIN_SECONDS
    while True:
        try:
            os.killpg(group, signal.SIGKILL)
        except ProcessLookupError:
            return True
        except OSError:
            return False
        try:
            if not linux_group_has_live_members(group):
                return True
        except (OSError, IndexError, ValueError):
            return False
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            return False
        time.sleep(min(remaining, 0.02))


def run_case(name, output, timeout, cancellation):
    result = {"case": name, "outcome": "interrupted", "exit_code": None, "artifact_dir": output.name}
    recovery_progress = []
    if cancellation.signum is not None:
        result["interruption"] = "cancelled"
        return result
    output.mkdir()
    trx = output / "case.trx"
    cmd = [
        "dotnet", "test", TEST_PROJECT, "-c", "Release", "--no-build", "--no-restore",
        "--settings", "test.runsettings", "--filter", f"FullyQualifiedName={name}",
        "--results-directory", str(output), "--logger", "trx;LogFileName=case.trx",
        "--blame-hang-timeout", f"{timeout - 15}s", "--blame-hang-dump-type", "none",
    ]
    with (output / "console.log").open("w", encoding="utf-8") as log:
        try:
            child = subprocess.Popen(cmd, cwd=ROOT, stdout=log, stderr=subprocess.STDOUT,
                                     start_new_session=os.name == "posix")
        except OSError:
            result["interruption"] = "launch-failed"
            return result
        code, timed_out = wait_for_test_exit(child, timeout, cancellation)
        cancelled = cancellation.signum is not None
        if timed_out or cancelled:
            stop_test_tree(child)
            code = child.returncode
        try:
            if cancelled:
                outcome, failure, interruption = "interrupted", None, "cancelled"
            else:
                outcome, failure, interruption = read_result(trx, name, code, timed_out, recovery_progress=recovery_progress)
            # A valid result proves the test outcome, not that its helpers exited.
            if LINUX_PROCESS_GROUPS and not (timed_out or cancelled) and not drain_exited_linux_group(child.pid):
                result["process_cleanup"] = "unverified"
        finally:
            child.wait()
    result.update(outcome=outcome, exit_code=code)
    if interruption is not None:
        result["interruption"] = interruption
    if failure is not None:
        result["failure"] = failure
    if name in SECURENOW_WORKER_CASES and outcome in ("passed", "failed"):
        result["worker_recovery_progress"] = recovery_progress
    return result


def summarize(revision, reports):
    counts = {status: sum(row["outcome"] == status for row in reports) for status in FINAL_OUTCOMES}
    return {
        "commit": revision, "selected": len(reports), "counts": counts,
        "unreported": len(reports) - sum(counts.values()), "cases": reports,
    }


def checkpoint(path, summary):
    # Install each complete snapshot in one same-directory rename. An interrupted
    # write cannot leave a truncated or missing previously published summary.
    with NamedTemporaryFile(mode="w", encoding="utf-8", dir=path.parent, delete=False) as temporary:
        temp_path = Path(temporary.name)
        try:
            json.dump(summary, temporary, indent=2)
            temporary.write("\n")
            temporary.close()
            temp_path.replace(path)
        finally:
            temp_path.unlink(missing_ok=True)


def read_fixture_summary(path, revision):
    summary = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(summary, dict) or summary.get("commit") != revision or not isinstance(summary.get("cases"), list):
        raise ValueError("fixture report is not from this revision")
    return summary


def record_fixture_timeout(path, revision, phase):
    summary = read_fixture_summary(path, revision)
    phases = summary.setdefault("fixture_timeouts", [])
    if not isinstance(phases, list) or any(item not in FIXTURE_PHASES for item in phases):
        raise ValueError("invalid fixture phases")
    if phase not in phases:
        phases.append(phase)
        checkpoint(path, summary)


def record_fixture_field(path, revision, field, outcome):
    summary = read_fixture_summary(path, revision)
    summary[field] = outcome
    checkpoint(path, summary)


def main(argv=None, cancellation=None):
    cancellation = cancellation if cancellation is not None else Cancellation()
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--results-dir", required=True, type=Path, help="New directory, or the directory from --prepare-only")
    parser.add_argument("--case", action="append", help="Exact fully qualified name; repeat to select multiple cases")
    parser.add_argument("--timeout-seconds", type=int, default=150, help="Limit per test process")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--prepare-only", action="store_true", help="Write the complete selection before fixture setup")
    mode.add_argument("--use-prepared", action="store_true", help="Run the same selection from an untouched prepared summary")
    mode.add_argument("--record-fixture-timeout", choices=FIXTURE_PHASES, help="Add a fixture timeout without changing test outcomes")
    mode.add_argument("--record-fixture-cleanup", choices=FIXTURE_CLEANUP_OUTCOMES,
                      help="Record cleanup verification without changing test outcomes")
    mode.add_argument("--record-fixture-setup-failure", choices=FIXTURE_SETUP_FAILURES,
                      help="Record a bounded setup error without changing test outcomes")
    args = parser.parse_args(argv)
    if args.timeout_seconds < 20:
        parser.error("the case timeout must be at least 20 seconds")

    output = args.results_dir.resolve()
    summary_path = output / "summary.json"
    revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    if args.record_fixture_timeout or args.record_fixture_cleanup or args.record_fixture_setup_failure:
        try:
            if args.record_fixture_timeout:
                record_fixture_timeout(summary_path, revision, args.record_fixture_timeout)
            elif args.record_fixture_cleanup:
                record_fixture_field(summary_path, revision, "fixture_cleanup", args.record_fixture_cleanup)
            else:
                record_fixture_field(summary_path, revision, "fixture_setup_failure", args.record_fixture_setup_failure)
        except (OSError, ValueError):
            parser.error("cannot annotate the existing focused SQL summary")
        return cancellation.exit_code or 0

    cases = args.case or (Path(__file__).parent / "focused-api-sql-cases.txt").read_text(encoding="utf-8").splitlines()
    if not cases or len(set(cases)) != len(cases) or not all(CASE_NAME.fullmatch(case) for case in cases):
        parser.error("provide unique fully qualified API test names")
    reports = [{"case": name, "outcome": "not-started", "artifact_dir": f"{index:02d}"}
               for index, name in enumerate(cases, 1)]
    initial = summarize(revision, reports)
    if args.use_prepared:
        try:
            prepared = json.loads(summary_path.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            parser.error("cannot read a prepared summary from the results directory")
        if prepared != initial:
            parser.error("prepared summary must match the revision and case selection and have no started cases")
    else:
        output.mkdir(parents=True, exist_ok=False)
        checkpoint(summary_path, initial)
        print(f"Selected cases: {json.dumps(cases)}", flush=True)
    if args.prepare_only or cancellation.signum is not None:
        return cancellation.exit_code or 0
    if not any(os.environ.get(key, "").strip() for key in ("ARCHLUCID_API_TEST_SQL", "ARCHLUCID_SQL_TEST")):
        parser.error("set ARCHLUCID_API_TEST_SQL or ARCHLUCID_SQL_TEST to the disposable SQL fixture")

    for index, name in enumerate(cases, 1):
        if cancellation.signum is not None:
            break
        row = reports[index - 1]
        row["outcome"] = "running"
        checkpoint(summary_path, summarize(revision, reports))
        print(f"[{index}/{len(cases)}] {name}", flush=True)
        started_ns = time.monotonic_ns()
        result = run_case(name, output / row["artifact_dir"], args.timeout_seconds, cancellation)
        result = dict(result, elapsed_ms=(time.monotonic_ns() - started_ns) // 1_000_000,
                      watchdog_budget_ms=args.timeout_seconds * 1_000)
        reports[index - 1] = result
        checkpoint(summary_path, summarize(revision, reports))
        reason = f" ({result['interruption']})" if "interruption" in result else ""
        print(f"  {result['outcome']}{reason}", flush=True)
        if "failure" in result:
            print(f"  {json.dumps(result['failure'], sort_keys=True)}", flush=True)
        if "worker_recovery_progress" in result:
            print(f"  Worker recovery observed: {json.dumps(result['worker_recovery_progress'])}", flush=True)
        if result.get("interruption") == "launch-failed":
            print("Could not start the .NET test process. No further cases were started.", file=sys.stderr, flush=True)
            break
        if result.get("process_cleanup") == "unverified":
            print("Could not verify test process cleanup. No further cases were started.", file=sys.stderr, flush=True)
            break
    counts = summarize(revision, reports)["counts"]
    print(json.dumps(counts, sort_keys=True))
    if cancellation.signum is not None:
        return cancellation.exit_code
    if any(row.get("process_cleanup") == "unverified" for row in reports):
        return 1
    return 0 if counts["passed"] == len(cases) else 1


if __name__ == "__main__":
    cancellation = Cancellation()
    for signum in (signal.SIGINT, signal.SIGTERM):
        signal.signal(signum, cancellation.request)
    sys.exit(main(cancellation=cancellation))
