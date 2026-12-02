"""The required deployment preflight must block an unverified release before Azure login."""

from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

from test_evaluate_engine_promotion import BASELINE, CANDIDATE, ROOT, evaluate, labelled, make_inputs, observed

import check_engine_release_promotion as release
import evaluate_engine_promotion as gate


class EngineReleasePreflightTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.path = Path(directory.name)
        self.policy, self.cohort, self.run = make_inputs()
        self.now = datetime(2026, 11, 30, 18, tzinfo=timezone.utc)
        self.approval = {
            "schemaVersion": 1, "targetReleaseSha": CANDIDATE, "baselineReleaseSha": BASELINE,
            "approvedAtUtc": "2026-11-30T00:00:00Z", "expiresAtUtc": "2026-12-01T00:00:00Z",
        }

    def write(self, name, value):
        (self.path / name).write_text(json.dumps(value), encoding="utf-8")
        return gate.digest(value)

    def prepare(self):
        self.approval.update(policySha256=self.write("policy.json", self.policy),
                             cohortSha256=self.write("cohort.json", self.cohort),
                             runSha256=self.write("paired-run.json", self.run))
        report = evaluate(self.policy, self.cohort, self.run)
        if report["decision"] != "pass":
            self.approval["observationsSha256"] = "a" * 64
            return report
        plan = gate.rehearsal(report, gate.digest(report), CANDIDATE, BASELINE,
                              self.approval["policySha256"], self.approval["cohortSha256"], self.approval["runSha256"])
        old = {"releaseSha": BASELINE, "enginePins": plan["rollbackEnginePins"]}
        new = {"releaseSha": CANDIDATE, "enginePins": plan["candidateEnginePins"]}
        self.observations = {"schemaVersion": 1, "kind": "isolated-engine-promotion-observations",
                             "rehearsalSha256": gate.digest(plan), "before": old, "afterPromotion": new,
                             "afterRollback": {"releaseSha": BASELINE, "enginePins": dict(old["enginePins"])}}
        self.approval["observationsSha256"] = self.write("observations.json", self.observations)
        return report

    def test_recomputes_pass_and_requires_exact_restored_product_identities(self):
        self.prepare()
        status, record = release.verify(self.path, self.approval, CANDIDATE, self.now)
        self.assertEqual(status, "pass")
        self.assertTrue(record["rollbackIdentityVerified"])
        self.assertEqual(record["rollbackReleaseSha"], BASELINE)
        self.assertFalse(record["promotionAuthorized"])
        self.observations["afterRollback"]["enginePins"]["SecureNow"] = (
            self.observations["afterPromotion"]["enginePins"]["SecureNow"])
        self.approval["observationsSha256"] = self.write("observations.json", self.observations)
        with self.assertRaisesRegex(ValueError, "exact promoted or restored engine"):
            release.verify(self.path, self.approval, CANDIDATE, self.now)

    def test_critical_miss_blocks_even_when_weighted_results_improve(self):
        self.run["cases"][0]["candidate"]["findings"].clear()
        for i in range(150):
            name = f"low-{i}"
            self.cohort["cases"][0]["labels"].append(labelled(name, "low"))
            self.run["cases"][0]["candidate"]["findings"].append(observed(name, "low"))
        report = self.prepare()
        weighted = report["metrics"]["ArchLucid"]["weighted"]
        self.assertGreater(weighted["candidate"]["recallBps"], weighted["baseline"]["recallBps"])
        status, record = release.verify(self.path, self.approval, CANDIDATE, self.now)
        self.assertEqual(status, "block")
        self.assertIn("confirmed_critical_regression", record["reasonCodes"])

    def test_missing_wrong_stale_or_single_product_evidence_fails_closed(self):
        self.prepare()
        for change in (
            {"expiresAtUtc": "2026-11-30T18:00:00Z"}, {"approvedAtUtc": "2026-11-30T18:01:00Z"},
            {"expiresAtUtc": "2026-12-08T12:00:00Z"}, {"targetReleaseSha": "b" * 40},
            {"policySha256": "f" * 64}, {"baselineReleaseSha": "b" * 40},
        ):
            with self.subTest(change=change), self.assertRaises(ValueError):
                release.verify(self.path, {**self.approval, **change}, CANDIDATE, self.now)
        (self.path / "observations.json").unlink()
        with self.assertRaises(FileNotFoundError):
            release.verify(self.path, self.approval, CANDIDATE, self.now)
        self.policy, self.cohort, self.run = make_inputs(("ArchLucid",))
        self.prepare()
        with self.assertRaisesRegex(ValueError, "both products"):
            release.verify(self.path, self.approval, CANDIDATE, self.now)

    def test_cli_rejects_missing_approval_and_writes_bounded_receipt(self):
        receipt = self.path / "receipt.json"
        script = ROOT / "scripts/assurance/check_engine_release_promotion.py"
        outcome = subprocess.run(
            [sys.executable, str(script), "--candidate", CANDIDATE,
             "--bundle", str(self.path), "--receipt", str(receipt)],
            env={**os.environ, "FND081_APPROVAL_PINS": ""}, capture_output=True, text=True, check=False)
        self.assertEqual(outcome.returncode, 2, outcome.stderr)
        self.assertEqual(json.loads(receipt.read_text())["decision"], "invalid")

    def test_shadow_writes_non_authorizing_receipts_for_restored_and_critical_cases(self):
        script = ROOT / "scripts/assurance/check_engine_release_promotion.py"
        now = datetime.now(timezone.utc)
        self.approval.update(approvedAtUtc=(now - timedelta(minutes=1)).isoformat().replace("+00:00", "Z"),
                             expiresAtUtc=(now + timedelta(minutes=2)).isoformat().replace("+00:00", "Z"))
        for miss in (False, True):
            with self.subTest(critical_miss=miss):
                if miss:
                    self.run["cases"][0]["candidate"]["findings"].clear()
                self.prepare()
                receipt = self.path / f"shadow-{miss}.json"
                process = subprocess.run(
                    [sys.executable, str(script), "--shadow", "--candidate", CANDIDATE,
                     "--bundle", str(self.path), "--receipt", str(receipt)],
                    env={**os.environ, "FND081_APPROVAL_PINS": json.dumps(self.approval)},
                    capture_output=True, text=True, check=False)
                actual = json.loads(receipt.read_text())
                self.assertEqual(actual["kind"], "fnd081-release-shadow")
                self.assertFalse(actual["promotionAuthorized"])
                self.assertEqual(actual["targetReleaseSha"], CANDIDATE)
                self.assertEqual(actual["evidence"]["rollbackReleaseSha"], BASELINE)
                self.assertEqual(actual["evidence"]["rollbackIdentityVerified"], not miss)
                self.assertEqual(actual["decision"], "block" if miss else "pass")
                self.assertEqual(process.returncode, int(miss))
                if miss:
                    self.assertIn("confirmed_critical_regression", actual["evidence"]["reasonCodes"])
                    with self.assertRaisesRegex(ValueError, "observed rollback release"):
                        release.verify(self.path, {**self.approval, "baselineReleaseSha": "b" * 40},
                                       CANDIDATE, now, shadow=True)

    def test_workflows_guard_before_cloud_login_and_keep_rollback_path_separate(self):
        cd = (ROOT / ".github/workflows/cd.yml").read_text(encoding="utf-8")
        staging = (ROOT / ".github/workflows/cd-staging-on-merge.yml").read_text(encoding="utf-8")
        action = (ROOT / ".github/actions/fnd081-engine-promotion/action.yml").read_text(encoding="utf-8")
        marker = "uses: ./.github/actions/fnd081-engine-promotion"
        for workflow, candidate in ((cd, "github.sha"), (staging, "inputs.target_sha")):
            with self.subTest(candidate=candidate):
                self.assertEqual(workflow.count(marker), 1)
                self.assertLess(workflow.index(marker), workflow.index("uses: azure/login@v3"))
                self.assertIn("candidate: ${{ " + candidate + " }}", workflow)
        self.assertLess(staging.index("ref: ${{ github.workflow_sha }}"), staging.index(marker))
        self.assertIn("needs: build-push-images", cd)
        self.assertIn("if: (github.event.inputs.action || 'deploy') == 'rollback'", cd)
        self.assertIn("inputs.mode == 'required'", action)
        self.assertNotIn("continue-on-error", action)


if __name__ == "__main__":
    unittest.main()
