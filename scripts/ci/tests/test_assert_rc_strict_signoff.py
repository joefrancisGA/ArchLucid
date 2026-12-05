"""Tests for assert_rc_strict_signoff.py fail-closed RC guard."""

from __future__ import annotations

import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from datetime import datetime, timedelta, timezone
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
CI = REPO_ROOT / "scripts" / "ci"


def run_assert(*args: str) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        [sys.executable, str(CI / "assert_rc_strict_signoff.py"), *args],
        cwd=REPO_ROOT,
        capture_output=True,
        text=True,
        check=False,
    )


class AssertRcStrictSignoffTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp_dir = Path(tempfile.mkdtemp(prefix="assert-rc-strict-"))

    def tearDown(self) -> None:
        shutil.rmtree(self.temp_dir, ignore_errors=True)

    def _write_minimal_pass_bundle(self, bundle: Path) -> None:
        (bundle / "release-confidence-rollup.json").write_text(
            json.dumps(
                {
                    "schema": "archlucid.release-confidence-rollup.v1",
                    "generatedUtc": datetime.now(timezone.utc).isoformat(),
                    "strictDisposition": "PASS",
                    "strictBlockingReasons": [],
                }
            )
            + "\n",
            encoding="utf-8",
        )
        (bundle / "rc-evidence-signoff-bundle.json").write_text(
            json.dumps(
                {
                    "schema": "archlucid.rc-evidence-signoff-bundle.v1",
                    "generatedUtc": datetime.now(timezone.utc).isoformat(),
                    "overallDisposition": "PASS",
                    "references": {
                        "releaseConfidenceRollup": "release-confidence-rollup.json",
                        "rcGoNoGoVerdict": "rc-go-no-go-verdict.json",
                    },
                }
            )
            + "\n",
            encoding="utf-8",
        )
        (bundle / "rc-go-no-go-verdict.json").write_text(
            json.dumps({"schema": "archlucid.rc-go-no-go-verdict.v1", "generatedUtc": datetime.now(timezone.utc).isoformat(), "verdict": "PASS"})
            + "\n",
            encoding="utf-8",
        )
        (bundle / "release-smoke-live-ui-sql-result.json").write_text(
            json.dumps(
                {
                    "schema": "archlucid.release-smoke-result.v1",
                    "profile": "ReleaseCandidate",
                    "evidenceKind": "live-ui-sql-parity",
                    "verdict": "Pass",
                    "status": "PASS",
                }
            )
            + "\n",
            encoding="utf-8",
        )

    def test_nominated_rc_rechecks_pinned_impact_before_signoff(self) -> None:
        bundle = self.temp_dir / "nominated"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        evidence = REPO_ROOT / "docs/assurance/evidence/fnd123/a253e199/prediction.json"
        suite = REPO_ROOT / "tests/assurance/fnd123/operational-worlds.json"
        suite_pin = "b93bb1528d84d77572b660793592e9a8341eef497b6bfc0730cdfa1242b1ef48"
        pin = "cb5af10f8e3ac4dda6c4cecdb9d66279c82fb5949afa7b282cffc9e7cf8a87f5"
        release = "a253e199606f2458f2cd2b9e88bc25783f10b311"
        output = self.temp_dir / "decision.json"

        def check(*args: str) -> tuple[int, dict]:
            result = run_assert("--bundle-dir", str(bundle), "--require-pass", "--require-live-parity-artifact",
                                "--json-out", str(output), *args)
            return result.returncode, json.loads(output.read_text(encoding="utf-8"))

        def config(path=evidence, prediction_pin=pin, sha=release) -> tuple[str, ...]:
            return ("--require-operational-impact", "--operational-impact-release-sha", sha,
                    "--operational-impact-suite", str(suite), "--operational-impact-suite-sha256", suite_pin,
                    "--operational-impact-prediction", str(path), "--operational-impact-prediction-sha256", prediction_pin)

        code, report = check(*config())
        self.assertEqual((code, report["disposition"]), (0, "PASS"))
        self.assertEqual(report["operationalImpact"], {
            "releaseSha": release, "decision": "no_hold_from_this_check", "reason": "exact_pinned_pass",
            "promotionAuthorized": False,
        })

        changed = json.loads(evidence.read_text(encoding="utf-8"))
        first = changed["cases"][0]["impact"]
        first["safety"] = "unknown" if first["safety"] != "unknown" else "unsafe"
        bad = self.temp_dir / "regressed.json"
        bad.write_text(json.dumps(changed), encoding="utf-8")
        bad_pin = hashlib.sha256(json.dumps(changed, ensure_ascii=True, sort_keys=True,
                                             separators=(",", ":")).encode("ascii")).hexdigest()
        incomplete = json.loads(evidence.read_text(encoding="utf-8"))
        incomplete["cases"].pop()
        partial = self.temp_dir / "incomplete.json"
        partial.write_text(json.dumps(incomplete), encoding="utf-8")
        partial_pin = hashlib.sha256(json.dumps(incomplete, ensure_ascii=True, sort_keys=True,
                                                 separators=(",", ":")).encode("ascii")).hexdigest()

        for reason, args in (
            ("missing_strict_operational_impact_inputs", ("--require-operational-impact",)),
            ("missing_evidence", config(self.temp_dir / "absent.json")),
            ("different_revision", config(sha="1" * 40)),
            ("invalid_evidence", config(prediction_pin="0" * 64)),
            ("missing_cases", config(partial, partial_pin)),
            ("regression_or_observed_hold", config(bad, bad_pin)),
        ):
            with self.subTest(reason=reason):
                code, report = check(*args)
                self.assertEqual((code, report["disposition"]), (1, "HOLD"))
                self.assertEqual(report["operationalImpact"]["reason"], reason)
                self.assertIs(report["operationalImpact"]["promotionAuthorized"], False)
                self.assertEqual(report["blockingReasons"][0]["field"], "operationalImpact")

        # Impact is only one check. A valid result cannot clear a separate signoff failure.
        (bundle / "rc-go-no-go-verdict.json").unlink()
        code, report = check(*config())
        self.assertEqual((code, report["disposition"]), (1, "HOLD"))
        self.assertEqual(report["operationalImpact"]["decision"], "no_hold_from_this_check")
        self.assertTrue(any(row["artifact"] == "rc-go-no-go-verdict.json" for row in report["blockingReasons"]))

    def test_require_pass_fails_on_empty_bundle(self) -> None:
        bundle = self.temp_dir / "empty"
        bundle.mkdir()
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("::error::", result.stderr)

    def test_require_pass_succeeds_with_complete_bundle(self) -> None:
        bundle = self.temp_dir / "pass"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        result = run_assert(
            "--bundle-dir",
            str(bundle),
            "--require-pass",
            "--require-live-parity-artifact",
        )
        self.assertEqual(result.returncode, 0, msg=result.stderr or result.stdout)

    def test_live_parity_artifact_validates_evidence_kind(self) -> None:
        bundle = self.temp_dir / "bad-parity"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        (bundle / "release-smoke-live-ui-sql-result.json").write_text(
            json.dumps({"profile": "ReleaseCandidate", "evidenceKind": "release-smoke", "verdict": "Pass"})
            + "\n",
            encoding="utf-8",
        )
        result = run_assert(
            "--bundle-dir",
            str(bundle),
            "--require-pass",
            "--require-live-parity-artifact",
        )
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("live-ui-sql-parity", result.stderr)

    def test_reference_to_wrong_artifact_blocks_signoff(self) -> None:
        bundle = self.temp_dir / "wrong-reference"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "rc-evidence-signoff-bundle.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["references"]["releaseConfidenceRollup"] = "unrelated.json"
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("references.releaseConfidenceRollup", result.stderr)

    def test_non_pass_synonym_does_not_approve_strict_signoff(self) -> None:
        bundle = self.temp_dir / "non-pass"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "release-confidence-rollup.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["strictDisposition"] = "READY"
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("strictDisposition", result.stderr)

    def test_live_parity_conflicting_status_blocks_signoff(self) -> None:
        bundle = self.temp_dir / "conflicting-parity"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "release-smoke-live-ui-sql-result.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["status"] = "FAIL"
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass", "--require-live-parity-artifact")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("(status)", result.stderr)

    def test_wrong_artifact_schema_blocks_signoff(self) -> None:
        bundle = self.temp_dir / "wrong-schema"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "rc-go-no-go-verdict.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["schema"] = "unrelated.v1"
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("(schema)", result.stderr)

    def test_stale_artifact_blocks_strict_signoff(self) -> None:
        bundle = self.temp_dir / "stale"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "rc-go-no-go-verdict.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["generatedUtc"] = (datetime.now(timezone.utc) - timedelta(days=8)).isoformat()
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("(generatedUtc)", result.stderr)

    def test_future_artifact_blocks_strict_signoff(self) -> None:
        bundle = self.temp_dir / "future"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "release-confidence-rollup.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["generatedUtc"] = (datetime.now(timezone.utc) + timedelta(days=30)).isoformat()
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("timestamp is in the future", result.stderr)

    def test_live_parity_wrong_schema_blocks_signoff(self) -> None:
        bundle = self.temp_dir / "parity-schema"
        bundle.mkdir()
        self._write_minimal_pass_bundle(bundle)
        path = bundle / "release-smoke-live-ui-sql-result.json"
        payload = json.loads(path.read_text(encoding="utf-8"))
        payload["schema"] = "unrelated.v1"
        path.write_text(json.dumps(payload), encoding="utf-8")
        result = run_assert("--bundle-dir", str(bundle), "--require-pass", "--require-live-parity-artifact")
        self.assertEqual(result.returncode, 1, msg=result.stderr or result.stdout)
        self.assertIn("(schema)", result.stderr)


if __name__ == "__main__":
    unittest.main()
