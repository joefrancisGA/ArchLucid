#!/usr/bin/env python3
"""Smoke: print_fnd086_gops18_pilot_evidence_template.py emits pilot placeholders."""

import subprocess
import unittest


class Fnd086Gops18PilotEvidenceTemplateTests(unittest.TestCase):
    def test_emits_pilot_evidence_placeholders(self) -> None:
        completed = subprocess.run(
            [
                "python3",
                "scripts/assurance/print_fnd086_gops18_pilot_evidence_template.py",
                "--commit-sha",
                "abcdef0123456789abcdef0123456789abcdef01",
            ],
            check=True,
            capture_output=True,
            text=True,
        )
        output = completed.stdout
        self.assertIn("G-OPS-18 / FND-086 1d pilot evidence", output)
        self.assertIn("EnableDependencyAwareAnalysisReuse", output)
        self.assertIn("Fnd116CrossProductConflictGateHarnessTests", output)
        self.assertIn("abcdef0123456789abcdef0123456789abcdef01", output)
        self.assertIn("Rollout authorized: false", output)
        self.assertIn("Post-rehearsal owner checklist", output)
        self.assertIn("Rehearsal passed:", output)
        self.assertIn("fnd086-control-change-recompute.json", output)
        self.assertIn("fnd086-new-path.json", output)
        self.assertIn("ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843", output)


if __name__ == "__main__":
    unittest.main()