#!/usr/bin/env python3
"""Smoke: print_fnd110_live_supersession_proof_template.py emits ops placeholders."""

import subprocess
import unittest


class Fnd110SupersessionProofTemplateTests(unittest.TestCase):
    def test_emits_assessment_corrections_curl_placeholders(self) -> None:
        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/print_fnd110_live_supersession_proof_template.py",
                "--run-id",
                "f0011000-0000-4000-8000-000000000099",
            ],
            check=True,
            capture_output=True,
            text=True,
        )
        output = completed.stdout
        self.assertIn("curl -sS -G", output)
        self.assertIn("assessment-corrections", output)
        self.assertIn("Fnd116CommitConflictGateTests", output)
        self.assertIn("SqlAssessmentCorrectionSupersessionStoreTests", output)
        self.assertIn("originalDescriptorSha256", output)
        self.assertIn("f0011000-0000-4000-8000-000000000099", output)


if __name__ == "__main__":
    unittest.main()