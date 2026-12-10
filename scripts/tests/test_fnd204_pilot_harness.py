import json
import subprocess
import sys
import unittest
from pathlib import Path


REPO = Path(__file__).resolve().parents[2]
FIXTURE = REPO / "tests" / "assurance" / "fnd204" / "closure-comparison-cases.json"


class Fnd204PilotHarnessTests(unittest.TestCase):
    def test_fixture_passes(self):
        proc = subprocess.run(
            [sys.executable, str(REPO / "scripts" / "assurance" / "fnd204_pilot_ai_comparison_harness.py"), str(FIXTURE)],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
        payload = json.loads(proc.stdout)
        self.assertEqual(payload["failedCount"], 0)


if __name__ == "__main__":
    unittest.main()