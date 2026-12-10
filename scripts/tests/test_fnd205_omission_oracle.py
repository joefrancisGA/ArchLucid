import json
import unittest
from pathlib import Path

from scripts.assurance.fnd205_omission_oracle import run_fixture


REPO = Path(__file__).resolve().parents[2]
FIXTURE = REPO / "tests" / "assurance" / "fnd205" / "omission-oracle-cases.json"


class Fnd205OmissionOracleTests(unittest.TestCase):
    def test_negative_control_flags_suppressed_exposure(self):
        candidate = {
            "sn-public-lb-direct-disabled-indirect-live": ["indirect-lb-path"],
            "sn-verified-non-reachability": [],
            "sn-incomplete-evidence": [],
            "sn-suppressed-known-exposure": [],
        }
        report = run_fixture(FIXTURE, candidate)
        self.assertTrue(report["negativeControl"]["failed"])

    def test_complete_candidate_passes_labeled_snapshots(self):
        candidate = {
            "sn-public-lb-direct-disabled-indirect-live": ["indirect-lb-path"],
            "sn-verified-non-reachability": [],
            "sn-incomplete-evidence": [],
            "sn-suppressed-known-exposure": ["hidden-lb-path"],
        }
        report = run_fixture(FIXTURE, candidate)
        self.assertFalse(report["failed"])


if __name__ == "__main__":
    unittest.main()