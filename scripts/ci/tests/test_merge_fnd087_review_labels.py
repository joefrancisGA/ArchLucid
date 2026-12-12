"""Tests for offline FND-087 adjudication label merge."""
import hashlib
import importlib.util
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MODULE = ROOT / "scripts/assurance/merge_fnd087_review_labels.py"


def load_module():
    spec = importlib.util.spec_from_file_location("merge_fnd087_review_labels", MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class MergeFnd087ReviewLabelsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.merge = load_module()

    def cohort_with_dual_window(self):
        return {
            "schemaVersion": 1,
            "cohortId": "example",
            "evidenceClass": "reviewed-export",
            "profiles": [],
            "dualWindowReplay": {
                "capacity": 2,
                "baselineWeightOverrides": {"Severity": 0.7},
                "candidateWeightOverrides": {"Severity": 0.7},
                "unionRemainderSampling": {"seed": "seed-v1", "justBelowCount": 1, "deeperCount": 0},
                "windows": [
                    {
                        "id": "before",
                        "rankedAt": "2026-12-07T12:00:00Z",
                        "findings": [
                            {"id": "top-a", "severity": "high", "hasActiveException": False,
                             "legacyCompensatingControlsPresent": False},
                            {"id": "below-a", "severity": "low", "hasActiveException": False,
                             "legacyCompensatingControlsPresent": False},
                        ],
                    },
                ],
            },
        }

    def test_merges_window_scoped_labels(self):
        cohort = self.cohort_with_dual_window()
        labels = {
            "schemaVersion": 1,
            "labels": [
                {"windowId": "before", "caseId": "top-a", "reviewPriority": True},
                {"windowId": "before", "caseId": "below-a", "reviewPriority": False},
            ],
        }
        merged, touched = self.merge.merge_labels(cohort, self.merge._parse_labels(labels))
        self.assertEqual(["before/below-a", "before/top-a"], touched)
        findings = merged["dualWindowReplay"]["windows"][0]["findings"]
        by_id = {item["id"]: item for item in findings}
        self.assertTrue(by_id["top-a"]["reviewPriority"])
        self.assertFalse(by_id["below-a"]["reviewPriority"])

    def test_report_enforces_blinded_frame(self):
        cohort = self.cohort_with_dual_window()
        report = {
            "dualWindowReplay": {
                "windows": [
                    {
                        "id": "before",
                        "blindedReview": {
                            "reviewerPacket": {
                                "cases": [{"caseId": "top-a"}, {"caseId": "below-a"}],
                            },
                        },
                    },
                ],
            },
        }
        labels = self.merge._parse_labels({
            "schemaVersion": 1,
            "labels": [{"windowId": "before", "caseId": "top-a", "reviewPriority": True}],
        })
        with self.assertRaises(SystemExit):
            self.merge.merge_labels(cohort, labels, report=report, require_complete=True)

    def test_cli_writes_output_and_digest(self):
        cohort = self.cohort_with_dual_window()
        labels = {
            "schemaVersion": 1,
            "labels": [{"windowId": "before", "caseId": "top-a", "reviewPriority": True}],
        }
        with tempfile.TemporaryDirectory() as scratch:
            cohort_path = Path(scratch) / "cohort.json"
            labels_path = Path(scratch) / "labels.json"
            out_path = Path(scratch) / "merged.json"
            cohort_path.write_text(json.dumps(cohort), encoding="utf-8")
            labels_path.write_text(json.dumps(labels), encoding="utf-8")
            rc = self.merge.main([
                str(cohort_path),
                str(labels_path),
                "-o",
                str(out_path),
                "--allow-extra",
            ])
            self.assertEqual(0, rc)
            self.assertEqual(cohort_path.read_text(encoding="utf-8"), json.dumps(cohort))
            merged = json.loads(out_path.read_text(encoding="utf-8"))
            self.assertTrue(merged["dualWindowReplay"]["windows"][0]["findings"][0]["reviewPriority"])
            digest = hashlib.sha256(out_path.read_bytes()).hexdigest()
            self.assertEqual(64, len(digest))


if __name__ == "__main__":
    unittest.main()