"""Validates the FND-179 dedup-proposal cohort manifest and offline summarizer."""
import json
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MANIFEST = ROOT / "scripts/assurance/regression-evidence/fnd179-dedup-proposal-cohort.json"
REPORT = ROOT / "scripts/assurance/regression-evidence/fnd179-synthetic-cohort-report.json"
SUMMARIZER = ROOT / "scripts/assurance/summarize_fnd179_dedup_proposal_cohort.py"


class Fnd179CohortManifestTests(unittest.TestCase):
    def test_manifest_is_well_formed(self):
        doc = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(doc["schemaVersion"], "fnd179-cohort/v1")
        self.assertIn(doc["status"], {"template", "authorized"})
        self.assertEqual(doc["baseline"], "deterministic-v1-dedupe")
        self.assertEqual(doc["proposalEngine"], "read-only-preview")
        self.assertIsInstance(doc["cohorts"], list)
        self.assertGreaterEqual(len(doc["cohorts"]), 1)

        for row in doc["cohorts"]:
            self.assertIn("cohortId", row)
            self.assertIn("reportSha256", row)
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
        self.assertEqual(summary["schemaVersion"], "fnd179-summary/v1")
        self.assertEqual(summary["totals"]["usefulReviewsCaught"], 1)
        self.assertEqual(summary["totals"]["noisyReferrals"], 2)
        self.assertEqual(summary["totals"]["missedUsefulReviews"], 0)
        self.assertEqual(summary["totals"]["baselineOnlyMatches"], 1)

    def test_summarizer_rejects_tampered_report(self):
        tampered = json.loads(REPORT.read_text(encoding="utf-8"))
        tampered["noisyReferrals"] = 99
        tmp = ROOT / "scripts/assurance/regression-evidence/fnd179-tampered-report.json"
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
