from pathlib import Path
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/assurance"))
import evaluate_operational_impact as impact
import paired_engine_evaluation as paired
from preview_operational_impact_release import preview


SUITE = ROOT / "tests/assurance/fnd123/operational-worlds.json"
RETAINED = ROOT / "docs/assurance/evidence/fnd123/a253e199/prediction.json"
RELEASE = "a253e199606f2458f2cd2b9e88bc25783f10b311"
SUITE_PIN = "b93bb1528d84d77572b660793592e9a8341eef497b6bfc0730cdfa1242b1ef48"
PREDICTION_PIN = "cb5af10f8e3ac4dda6c4cecdb9d66279c82fb5949afa7b282cffc9e7cf8a87f5"


class ReleasePreviewTests(unittest.TestCase):
    def preview(self, path=RETAINED, pin=PREDICTION_PIN, release=RELEASE):
        report = preview(release=release, suite_path=SUITE, suite_pin=SUITE_PIN,
                         prediction_path=path, prediction_pin=pin)
        self.assertIs(report["promotionAuthorized"], False)
        return report

    def test_exact_retained_pass_removes_only_this_hold(self):
        report = self.preview()
        self.assertEqual(report["decision"], "no_hold_from_this_check")
        self.assertEqual(report["reason"], "exact_pinned_pass")
        self.assertEqual(report["assurance"]["missingCases"], [])

    def test_missing_invalid_and_wrong_revision_are_distinct_holds(self):
        with tempfile.TemporaryDirectory() as temp:
            self.assertEqual(self.preview(Path(temp) / "absent.json")["reason"], "missing_evidence")
        self.assertEqual(self.preview(pin="0" * 64)["reason"], "invalid_evidence")
        self.assertEqual(self.preview(release="1" * 40)["reason"], "different_revision")

    def test_partial_and_regressed_evidence_hold_even_when_new_bytes_have_a_valid_pin(self):
        for expected in ("missing_cases", "regression_or_observed_hold"):
            with self.subTest(expected=expected), tempfile.TemporaryDirectory() as temp:
                changed = paired.read(RETAINED)
                if expected == "missing_cases":
                    changed["cases"].pop()
                else:
                    output = changed["cases"][0]["impact"]
                    output["safety"] = "unknown" if output["safety"] != "unknown" else "unsafe"
                path = Path(temp) / "candidate.json"
                path.write_bytes(paired.canonical(changed))
                report = self.preview(path, impact.digest(changed))
                self.assertEqual(report["decision"], "would_hold")
                self.assertEqual(report["reason"], expected)
