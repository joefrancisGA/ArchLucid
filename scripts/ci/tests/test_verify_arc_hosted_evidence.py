import json
from pathlib import Path
import sys
import tempfile
import unittest
from xml.etree import ElementTree as ET

import test_verify_fresh_golden_trace_pair as trace_fixture


sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "assurance"))
import verify_arc_hosted_evidence as check


class ArcHostedEvidenceTests(unittest.TestCase):
    checkout = "a" * 40

    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.bundle = Path(work.name)

    def write(self, name, obj):
        target = self.bundle / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(json.dumps(obj), encoding="utf-8")
        return target

    def trx(self, name, test_cases):
        root = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
        for test, outcome in test_cases:
            ET.SubElement(root, "UnitTestResult", testName=test, outcome=outcome)
        path = self.bundle / name
        ET.ElementTree(root).write(path, encoding="utf-8")
        return path

    def log(self, *lines):
        target = self.bundle / "restart.log"
        target.write_text("\n".join(lines), encoding="utf-8")
        return target

    def test_timed_out_phase_survives_the_runner_error(self):
        rec = self.log(*(f"2026-12-02T12:34:56.1234567Z rehearsal-phase={p}" for p in check.PHASES[:6]),
                       "2026-12-02T12:35:36.1234567Z rehearsal-failed-phase=catalog-create exit=124",
                       "2026-12-02T12:35:36.1234567Z ##[error]Process completed with exit code 124.")
        self.assertEqual({"status": "failed", "phase": "catalog-create", "exit": 124}, check.restart_verdict(rec))

    def test_historical_timeout_has_no_invented_phase(self):
        rec = self.log("printf 'rehearsal-failed-phase=catalog-create exit=124\\n'",
                       "2026-12-02T12:34:56.1234567Z ##[error]Process completed with exit code 124.")
        self.assertEqual({"status": "unattributed_failure", "exit": 124}, check.restart_verdict(rec))

    def test_complete_restart_and_conflicting_failures(self):
        lines = [f"rehearsal-phase={p}" for p in check.PHASES]
        self.assertEqual({"status": "passed"}, check.restart_verdict(self.log(*lines)))
        self.assertEqual({"status": "incomplete"}, check.restart_verdict(self.log(*lines[:-1])))
        self.assertEqual({"status": "invalid"}, check.restart_verdict(self.log(*lines[:-2], lines[-1])))
        self.assertEqual({"status": "invalid"}, check.restart_verdict(
            self.log(*lines, "rehearsal-failed-phase=complete exit=124")))

    def test_contract_uses_only_the_exact_unskipped_result(self):
        name = "golden-contract.trx"
        expected = {check.CONTRACT}
        self.assertEqual("passed", check.trx_verdict(self.trx(name, [(check.CONTRACT, "Passed")]), expected))
        self.assertEqual("not_passed", check.trx_verdict(
            self.trx(name, [(check.CONTRACT, "NotExecuted")]), expected))
        self.assertEqual("failed", check.trx_verdict(self.trx(name, [(check.CONTRACT, "Failed")]), expected))
        self.assertEqual("invalid", check.trx_verdict(self.trx(name, [("Other.Test", "Passed")]), expected))
        self.assertEqual("invalid", check.trx_verdict(
            self.trx(name, [(check.CONTRACT, "Passed")] * 2), expected))

    def fresh_summary(self):
        return dict(commit=self.checkout, selected=1, unreported=0,
                    counts=dict(passed=1, failed=0, skipped=0, interrupted=0),
                    cases=[dict(case=check.FRESH_CASE, outcome="passed", exit_code=0)])

    def test_fresh_exports_require_both_the_sql_run_pin_and_valid_pair(self):
        fixture = trace_fixture.FreshTracePairTests()
        fixture.setUp()
        self.addCleanup(fixture.doCleanups)
        comparison = self.bundle / "fresh-golden-traces"
        comparison.mkdir()
        for src in fixture.folder.iterdir():
            (comparison / src.name).write_bytes(src.read_bytes())
        summary = self.fresh_summary()
        self.write("fresh-export/summary.json", summary)
        self.assertEqual("passed", check.fresh_verdict(self.bundle, self.checkout))
        self.assertEqual("invalid", check.fresh_verdict(self.bundle, "b" * 40))
        summary["counts"]["passed"] = True
        self.write("fresh-export/summary.json", summary)
        self.assertEqual("invalid", check.fresh_verdict(self.bundle, self.checkout))
        self.write("fresh-export/summary.json", self.fresh_summary())
        (comparison / "gc-001-fresh-b.json").write_text("[]", encoding="utf-8")
        self.assertEqual("invalid", check.fresh_verdict(self.bundle, self.checkout))

    def test_failed_or_incomplete_fresh_run_does_not_read_as_pass(self):
        self.assertEqual("missing", check.fresh_verdict(self.bundle, self.checkout))
        summary = self.fresh_summary()
        self.write("fresh-export/summary.json", summary)
        self.assertEqual("invalid", check.fresh_verdict(self.bundle, self.checkout))
        summary["cases"][0]["outcome"] = "failed"
        self.write("fresh-export/summary.json", summary)
        self.assertEqual("failed", check.fresh_verdict(self.bundle, self.checkout))

    def complete_drift(self):
        items = [{"id": f"gc-{i:03}", "expectedCommittedManifestSha256": f"{i:064x}"} for i in range(1, 21)]
        baseline = self.write("locked-cohort.json", dict(schemaVersion=1, items=items))
        actuals = [{"id": row["id"], "committedManifestSha256": row["expectedCommittedManifestSha256"]}
                   for row in items]
        self.trx("simulator-drift.trx", [(case, "Passed") for case in sorted(check.DRIFT_CASES)])
        return baseline, actuals

    def test_drift_needs_full_distinct_locked_measurements(self):
        baseline, actuals = self.complete_drift()
        name = "drift/golden-cohort-drift-actuals.json"
        self.assertEqual("invalid", check.drift_verdict(self.bundle, baseline))
        self.write(name, actuals[:-1])
        self.assertEqual("invalid", check.drift_verdict(self.bundle, baseline))
        self.write(name, actuals[:-1] + actuals[:1])
        self.assertEqual("invalid", check.drift_verdict(self.bundle, baseline))
        self.write(name, actuals)
        self.assertEqual("passed", check.drift_verdict(self.bundle, baseline))
        actuals[0]["committedManifestSha256"] = "e" * 64
        self.write(name, actuals)
        self.assertEqual("failed", check.drift_verdict(self.bundle, baseline))

    def test_drift_not_run_even_when_actuals_exist(self):
        baseline, actuals = self.complete_drift()
        self.write("drift/golden-cohort-drift-actuals.json", actuals)
        self.trx("simulator-drift.trx", [
            (case, "NotExecuted" if case.endswith("_when_enabled") else "Passed")
            for case in sorted(check.DRIFT_CASES)
        ])
        self.assertEqual("not_passed", check.drift_verdict(self.bundle, baseline))
