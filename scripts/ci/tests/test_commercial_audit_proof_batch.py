"""Batch 4B contract tests: governance/audit proof reporters and catalog (TB-121–128)."""

from __future__ import annotations

import json
import unittest
from contextlib import redirect_stdout
from datetime import datetime, timedelta, timezone
from io import StringIO
from pathlib import Path
from ci_test_helpers import PYTHON

REPO_ROOT = Path(__file__).resolve().parents[3]
PROOF_SCRIPT = REPO_ROOT / "scripts" / "collect-first-pilot-proof.ps1"
CATALOG_SCRIPT = REPO_ROOT / "scripts" / "ci" / "check_audit_event_catalog.py"
TRIAGE_DOC = REPO_ROOT / "docs" / "runbooks" / "FIRST_PILOT_SUPPORT_TRIAGE.md"


class CommercialAuditProofBatchTests(unittest.TestCase):
    def test_proof_script_wires_batch_4b_artifacts(self) -> None:
        text = PROOF_SCRIPT.read_text(encoding="utf-8-sig")

        for token in (
            "Add-GovernanceOutcomeSummaryFinding",
            "Add-PolicyPackFreshnessFinding",
            "Add-BuyerSafeAuditEvidenceSummaryFinding",
            "governance-outcome-summary.md",
            "policy-pack-freshness.md",
            "audit-evidence-summary.md",
            "report_first_pilot_governance_outcome.py",
            "report_buyer_safe_audit_evidence_summary.py",
        ):
            self.assertIn(token, text)

    def test_triage_one_pager_exists(self) -> None:
        self.assertTrue(TRIAGE_DOC.is_file())
        body = TRIAGE_DOC.read_text(encoding="utf-8")
        self.assertIn("correlationId", body)
        self.assertIn("Buyer-safe", body)

    def test_audit_catalog_loads(self) -> None:
        import importlib.util
        import subprocess

        spec = importlib.util.spec_from_file_location("check_audit_event_catalog", CATALOG_SCRIPT)
        assert spec and spec.loader

        completed = subprocess.run(
            [PYTHON, str(CATALOG_SCRIPT)],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, completed.returncode, msg=completed.stderr)

    def test_policy_freshness_v2_schema_and_fixed_date_dispositions(self) -> None:
        import runpy
        import tempfile

        reporter = runpy.run_path(str(REPO_ROOT / "scripts" / "ci" / "report_policy_pack_freshness.py"))
        as_of = datetime(2026, 6, 1, 12, 0, tzinfo=timezone.utc)
        for age, freshness, disposition, returncode in (
            (10, "fresh", "PASS", 0),
            (90, "fresh", "PASS", 0),
            (91, "warn", "WARN", 0),
            (120, "warn", "WARN", 0),
            (180, "warn", "WARN", 0),
            (181, "stale", "HOLD", 1),
            (200, "stale", "HOLD", 1),
            (None, "unknown", "WARN", 0),
        ):
            with self.subTest(age=age, freshness=freshness), tempfile.TemporaryDirectory() as tmp:
                root = Path(tmp)
                for index in range(8):
                    pack = root / "templates" / "policy-packs" / f"fixture-{index}"
                    pack.mkdir(parents=True)
                    reviewed = "" if age is None else (as_of.date() - timedelta(days=age)).isoformat()
                    (pack / "policy-pack.json").write_text(
                        json.dumps({"packManifest": {
                            "id": f"fixture-{index}",
                            "lastReviewedUtc": reviewed,
                        }}),
                        encoding="utf-8",
                    )

                out = root / "freshness.json"
                with redirect_stdout(StringIO()):
                    actual_exit = reporter["main"](["--repo-root", str(root), "--json-out", str(out)], now=as_of)
                self.assertEqual(returncode, actual_exit)
                payload = json.loads(out.read_text(encoding="utf-8"))
                self.assertEqual("archlucid.policy-pack-freshness.v2", payload["schema"])
                self.assertEqual(as_of.isoformat(), payload["generatedUtc"])
                self.assertEqual(8, payload["packCount"])
                self.assertEqual(180, payload["staleThresholdDays"])
                self.assertEqual(90, payload["warnThresholdDays"])
                self.assertEqual(disposition, payload["disposition"])
                self.assertEqual(8, len(payload["packs"]))
                self.assertTrue(all(row["freshness"] == freshness for row in payload["packs"]))
                self.assertTrue(all(row["ageDays"] == age for row in payload["packs"]))

    def test_live_policy_catalog_passes_freshness_gate(self) -> None:
        import subprocess
        import tempfile

        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "freshness.json"
            completed = subprocess.run(
                [
                    PYTHON,
                    str(REPO_ROOT / "scripts" / "ci" / "report_policy_pack_freshness.py"),
                    "--json-out",
                    str(out),
                ],
                cwd=REPO_ROOT,
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertTrue(out.is_file(), msg=completed.stderr or completed.stdout)
            payload = json.loads(out.read_text(encoding="utf-8"))
            self.assertEqual("archlucid.policy-pack-freshness.v2", payload["schema"])
            self.assertGreaterEqual(payload["packCount"], 8)
            self.assertEqual(payload["packCount"], len(payload["packs"]))
            stale = ", ".join(
                f"{row['packId']} ({row['ageDays']} days)" for row in payload["packs"] if row["freshness"] == "stale"
            )
            diagnosis = f"Live policy pack freshness {payload['disposition']}; stale packs: {stale or 'none'}."
            if completed.stderr.strip():
                diagnosis += f" {completed.stderr.strip()}"
            self.assertEqual(
                0, completed.returncode, msg=diagnosis,
            )


if __name__ == "__main__":
    unittest.main()
