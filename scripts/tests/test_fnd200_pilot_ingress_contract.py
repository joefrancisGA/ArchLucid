import subprocess
import sys
import unittest
from pathlib import Path


REPO = Path(__file__).resolve().parents[2]


class Fnd200PilotIngressContractTests(unittest.TestCase):
    def test_contract_ratchet_passes(self):
        proc = subprocess.run(
            [sys.executable, str(REPO / "scripts/ci/check_fnd200_pilot_ingress_contract.py")],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)


if __name__ == "__main__":
    unittest.main()