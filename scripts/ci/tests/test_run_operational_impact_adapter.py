import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts/assurance"))

import run_operational_impact_adapter as adapter


SUITE = ROOT / "tests/assurance/fnd123/operational-worlds.json"
RELEASE = "c" * 40

# Test double only. The expected result for one case is fixed independently of
# the transport. No fixture or oracle is read by the child.
PRODUCER = """
import hashlib, json, os, pathlib, sys
raw = sys.stdin.buffer.read()
req = json.loads(raw)
assert set(req) == {"schemaVersion", "scope", "suiteSha256", "releaseSha", "nonce", "cases"}
assert req["scope"] == "fnd123-synthetic-operations"
assert req["releaseSha"] == "c" * 40
assert len(req["nonce"]) == 64
assert all(set(case) == {"caseId", "inputs"} for case in req["cases"])
assert "FND123_TEST_SECRET" not in os.environ
assert pathlib.Path.cwd() == pathlib.Path(os.environ["HOME"])
billing = next(case for case in req["cases"] if case["caseId"] == "billing-worker-loss")
assert billing["inputs"]["removed"] == ["worker"]
row = {"caseId": billing["caseId"], "impact": {
    "services": {"billing": "unavailable", "worker": "unavailable"},
    "criticalOutages": [1, 1],
    "safety": "unsafe",
}}
response = {"schemaVersion": 1, "requestSha256": hashlib.sha256(raw).hexdigest(), "cases": [row]}
"""


class RuntimeAdapterTests(unittest.TestCase):
    def setUp(self):
        self.suite = adapter.paired.read(SUITE)
        self.suite_pin = adapter.impact.digest(self.suite)
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        self.work = Path(workspace.name)
        self.path = self.work / "adapter.py"

    def install(self, suffix="", prefix=PRODUCER):
        self.path.write_text(prefix + suffix + "\n", encoding="utf-8")
        return adapter.paired._digest_file(self.path)

    def run_adapter(self, pin, timeout=30):
        return adapter.run(self.suite, self.suite_pin, RELEASE, self.path, pin, timeout)

    def test_input_only_capture_and_partial_runtime_result_hold(self):
        pin = self.install("print(json.dumps(response))")
        with patch.dict("os.environ", {"FND123_TEST_SECRET": "test-only"}):
            prediction, report = self.run_adapter(pin)
            _, second = self.run_adapter(pin)
        self.assertEqual(RELEASE, prediction["releaseSha"])
        self.assertEqual("insufficient", report["status"])
        self.assertEqual(6, len(report["missingCases"]))
        self.assertEqual([], report["materialRegressions"])
        self.assertFalse(report["promotionAuthorized"])
        self.assertEqual(adapter.impact.digest(prediction), report["predictionSha256"])
        self.assertEqual(pin, report["adapterRun"]["adapterSha256"])
        self.assertNotEqual(report["adapterRun"]["requestSha256"], second["adapterRun"]["requestSha256"])

    def test_wrong_pin_and_unreviewed_suite_do_not_launch_runtime(self):
        pin = self.install("raise SystemExit(87)")
        with patch.object(adapter.paired, "_execute") as launch:
            with self.assertRaisesRegex(adapter.paired.EvaluationError, "adapter digest mismatch"):
                self.run_adapter("0" * 64)
            self.suite_pin = "0" * 64
            with self.assertRaisesRegex(adapter.paired.EvaluationError, "suite: digest mismatch"):
                self.run_adapter(pin)
            self.suite = copy.deepcopy(self.suite)
            self.suite["scope"] = "other-scope"
            self.suite_pin = adapter.impact.digest(self.suite)
            with self.assertRaisesRegex(adapter.paired.EvaluationError, "requires the FND-123 synthetic scope"):
                self.run_adapter(pin)
            launch.assert_not_called()

    def test_adapter_errors_are_not_turnable_into_predictions(self):
        for suffix, error in [
            ('response["requestSha256"] = "0" * 64; print(json.dumps(response))', "does not match this request"),
            ('print(json.dumps(response)); raise SystemExit(3)', "exited 3"),
            ('print("x" * (4 * 1024 * 1024 + 1))', "JSON byte budget"),
            ('print(\'{"schemaVersion": 1, "schemaVersion": 1}\')', "duplicate JSON field"),
            ('response["cases"].append(row); print(json.dumps(response))', "unknown or duplicate prediction"),
        ]:
            with self.subTest(error=error):
                with self.assertRaisesRegex(adapter.paired.EvaluationError, error):
                    self.run_adapter(self.install(suffix))
        with self.assertRaisesRegex(adapter.paired.EvaluationError, "timed out"):
            self.run_adapter(self.install("import time; time.sleep(10)"), timeout=1)

    def test_mutated_adapter_is_rejected(self):
        pin = self.install('pathlib.Path(__file__).write_text("changed"); print(json.dumps(response))')
        with self.assertRaisesRegex(adapter.paired.EvaluationError, "digest mismatch after execution"):
            self.run_adapter(pin)

    def test_cli_records_a_material_mismatch_and_never_overwrites_the_capture(self):
        pin = self.install('row["impact"]["safety"] = "safe"; print(json.dumps(response))')
        output = self.work / "receipt.json"
        command = [
            sys.executable, str(ROOT / "scripts/assurance/run_operational_impact_adapter.py"),
            "--suite", str(SUITE), "--suite-sha256", self.suite_pin, "--release-sha", RELEASE,
            "--adapter", str(self.path), "--adapter-sha256", pin, "--prediction-out", str(output),
        ]
        captured = subprocess.run(command, capture_output=True, check=False)
        self.assertEqual(1, captured.returncode, captured.stderr)
        report = adapter.paired.decode(captured.stdout, "CLI report")
        self.assertEqual("blocked", report["status"])
        self.assertEqual([{"caseId": "billing-worker-loss", "fields": ["safety"]}], report["materialRegressions"])
        self.assertEqual(report["predictionSha256"], adapter.impact.digest(adapter.paired.read(output)))
        original = output.read_bytes()
        rerun = subprocess.run(command, capture_output=True, check=False)
        self.assertEqual(2, rerun.returncode)
        self.assertFalse(rerun.stdout)
        self.assertEqual(original, output.read_bytes())

    def test_product_binding_invokes_predictor_with_inputs_and_omits_unsupported_cases(self):
        boundary = ROOT / "scripts" / "assurance"
        pin = self.install(prefix=f"""
import sys
sys.path.insert(0, {str(boundary)!r})
from operational_impact_adapter_protocol import serve

def predict(case_id, inputs, release):
    assert release == {"c" * 40!r}
    if case_id != "billing-worker-loss":
        return None
    assert inputs["removed"] == ["worker"]
    return {{"services": {{"billing": "unavailable", "worker": "unavailable"}},
             "criticalOutages": [1, 1], "safety": "unsafe"}}

sys.exit(serve(predict))
""")
        prediction, report = self.run_adapter(pin)
        self.assertEqual(["billing-worker-loss"], [case["caseId"] for case in prediction["cases"]])
        self.assertEqual("insufficient", report["status"])

    def test_product_binding_rejects_duplicate_requests_before_calling_predictor(self):
        import operational_impact_adapter_protocol as protocol

        row = self.suite["cases"][0]
        request = {"schemaVersion": 1, "scope": protocol.SYNTHETIC_SCOPE,
                   "suiteSha256": self.suite_pin, "nonce": "0" * 64, "releaseSha": RELEASE,
                   "cases": [{"caseId": row["id"], "inputs": row["inputs"]}] * 2}
        with self.assertRaisesRegex(adapter.paired.EvaluationError, "duplicate requested case"):
            protocol.respond(adapter.paired.canonical(request), lambda *_: self.fail("unexpected predictor call"))

    def test_complete_canned_response_can_pass_the_comparison_not_authorize_promotion(self):
        # Positive control for the transport only, not evidence of product correctness.
        canned = {row["id"]: row["expected"] for row in self.suite["cases"]}
        pin = self.install(prefix=f"""
import hashlib, json, sys
raw = sys.stdin.buffer.read()
results = {canned!r}
print(json.dumps({{"schemaVersion": 1, "requestSha256": hashlib.sha256(raw).hexdigest(),
                   "cases": [{{"caseId": row["caseId"], "impact": results[row["caseId"]]}}
                             for row in json.loads(raw)["cases"]]}}))
""")
        _, report = self.run_adapter(pin)
        self.assertEqual("pass", report["status"])
        self.assertFalse(report["promotionAuthorized"])
