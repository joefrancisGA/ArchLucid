import json
import subprocess
import tempfile
import unittest
from pathlib import Path
from ci_test_helpers import PYTHON


ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / "scripts" / "ci" / "assert_query_performance.py"
ALLOWLIST = ROOT / "tests" / "performance" / "query-allowlist.json"


class AssertQueryPerformanceTests(unittest.TestCase):
    def test_dry_run_exits_zero(self):
        proc = subprocess.run(
            [PYTHON, str(SCRIPT), "--dry-run"],
            cwd=str(ROOT),
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(proc.returncode, 0, proc.stderr + proc.stdout)

    def test_measurement_over_threshold_exits_nonzero(self):
        allow = json.loads(ALLOWLIST.read_text(encoding="utf-8"))

        inflated = [{"name": row["name"], "p95Ms": float(row["p95ThresholdMs"]) + 50.0} for row in allow]

        with tempfile.NamedTemporaryFile("w", suffix=".json", delete=False, encoding="utf-8") as tmp:
            json.dump({"queries": inflated}, tmp)
            tmp_path = Path(tmp.name)

        try:
            proc = subprocess.run(
                [PYTHON, str(SCRIPT), "--measurements-json", str(tmp_path)],
                cwd=str(ROOT),
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertNotEqual(proc.returncode, 0, proc.stdout)

        finally:
            tmp_path.unlink(missing_ok=True)

    def test_unknown_query_names_warn_only_when_under_threshold_subset(self):
        allow = json.loads(ALLOWLIST.read_text(encoding="utf-8"))

        qs = [{"name": row["name"], "p95Ms": float(row["p95ThresholdMs"]) * 0.1} for row in allow]
        qs.append({"name": "NotInAllowlistSandbox", "p95Ms": 1.0})

        with tempfile.NamedTemporaryFile("w", suffix=".json", delete=False, encoding="utf-8") as tmp:
            json.dump({"queries": qs}, tmp)
            tmp_path = Path(tmp.name)

        try:
            proc = subprocess.run(
                [PYTHON, str(SCRIPT), "--measurements-json", str(tmp_path)],
                cwd=str(ROOT),
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(proc.returncode, 0, proc.stderr + proc.stdout)
            self.assertIn("NotInAllowlistSandbox", proc.stdout)

        finally:
            tmp_path.unlink(missing_ok=True)


    def test_invalid_latency_or_ceiling_is_rejected(self):
        for field, value in (
            ("p95Ms", "NaN"), ("p95Ms", "-inf"), ("p95Ms", -1), ("p95Ms", True),
            ("p95ThresholdMs", "Infinity"), ("p95ThresholdMs", 0),
        ):
            with self.subTest(field=field, value=value), tempfile.TemporaryDirectory() as tmp:
                root = Path(tmp)
                allowlist = root / "allowlist.json"
                measurements = root / "measurements.json"
                row = {"name": "NamedQuery", "p95ThresholdMs": 100, "p95Ms": 12}
                row[field] = value
                allowlist.write_text(json.dumps([{"name": row["name"], "p95ThresholdMs": row["p95ThresholdMs"]}]), encoding="utf-8")
                measurements.write_text(json.dumps({"queries": [{"name": row["name"], "p95Ms": row["p95Ms"]}]}), encoding="utf-8")
                result = subprocess.run(
                    [PYTHON, str(SCRIPT), "--allowlist", str(allowlist),
                     "--measurements-json", str(measurements)],
                    capture_output=True, text=True, check=False,
                )
                self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
                self.assertIn(field, result.stderr)
                self.assertNotIn("allowlist: OK", result.stdout)


if __name__ == "__main__":
    unittest.main()
