"""Validates the FND-178 cohort manifest and offline summarizer."""
import json
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MANIFEST = ROOT / "scripts/assurance/regression-evidence/fnd178-finding-identity-cohort.json"
REPORT = ROOT / "scripts/assurance/regression-evidence/fnd178-synthetic-cohort-report.json"
SUMMARIZER = ROOT / "scripts/assurance/summarize_fnd178_finding_identity_cohort.py"
BASELINE = "adr0063-sha256-normalized-category-message-v1"


class Fnd178CohortManifestTests(unittest.TestCase):
    def test_manifest_is_well_formed(self):
        doc = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(doc["schemaVersion"], "fnd178-cohort/v1")
        self.assertIn(doc["status"], {"template", "authorized"})
        self.assertIsInstance(doc["cohorts"], list)
        self.assertGreaterEqual(len(doc["cohorts"]), 1)

        for row in doc["cohorts"]:
            for field in (
                "cohortId",
                "tenantId",
                "workspaceId",
                "projectId",
                "runId",
                "baselineIdentityAlgorithm",
                "v2CandidatePath",
                "reportSha256",
            ):
                self.assertIn(field, row)

            self.assertEqual(row["baselineIdentityAlgorithm"], BASELINE)
            self.assertEqual(len(row["reportSha256"]), 64)

    def test_summarizer_accepts_pinned_synthetic_report(self):
        completed = subprocess.run(
            [
                sys.executable,
                str(SUMMARIZER),
                "--manifest",
                str(MANIFEST),
                "--report",
                str(REPORT),
            ],
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(completed.returncode, 0, completed.stderr)
        summary = json.loads(completed.stdout)
        self.assertEqual(summary["schemaVersion"], "fnd178-summary/v1")
        self.assertEqual(summary["totals"]["cohortCount"], 1)
        self.assertEqual(summary["totals"]["v1EqualsV2"], 8)
        self.assertEqual(summary["totals"]["disagreements"], 2)
        self.assertEqual(summary["totals"]["v2Unavailable"], 1)

    def test_summarizer_rejects_tampered_report(self):
        tampered = json.loads(REPORT.read_text(encoding="utf-8"))
        tampered["disagreements"] = 99
        tmp = ROOT / "scripts/assurance/regression-evidence/fnd178-tampered-report.json"
        try:
            tmp.write_text(json.dumps(tampered, indent=2) + "\n", encoding="utf-8")
            completed = subprocess.run(
                [
                    sys.executable,
                    str(SUMMARIZER),
                    "--manifest",
                    str(MANIFEST),
                    "--report",
                    str(tmp),
                ],
                check=False,
                capture_output=True,
                text=True,
            )
            self.assertNotEqual(completed.returncode, 0)
            self.assertIn("digest mismatch", completed.stderr)
        finally:
            if tmp.exists():
                tmp.unlink()


if __name__ == "__main__":
    unittest.main()
