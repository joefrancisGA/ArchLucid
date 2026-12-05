"""Cross-process tests for the compiled operational-impact implementation."""

import argparse
from pathlib import Path
import random
import shlex
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

import evaluate_operational_impact as impact
import preview_operational_impact_release as preview
import run_operational_impact_adapter as adapter

RELEASE = "a" * 40


class RuntimeVerification(unittest.TestCase):
    suite = impact.paired.read(ROOT / "tests/assurance/fnd123/operational-worlds.json")
    suite_pin = impact.digest(suite)

    def request(self, cases, **changes):
        value = {"schemaVersion": 1, "scope": self.suite["scope"], "suiteSha256": self.suite_pin,
                 "releaseSha": RELEASE, "nonce": "0" * 64, "cases": cases}
        value.update(changes)
        return impact.paired.canonical(value)

    def invoke(self, raw):
        return subprocess.run(self.runtime, input=raw, capture_output=True, timeout=20, check=False)

    def predictions(self, cases):
        raw = self.request(cases)
        response = self.invoke(raw)
        self.assertEqual(0, response.returncode, response.stderr)
        decoded = impact.paired.decode(response.stdout, "runtime")
        self.assertEqual(impact.paired.sha(raw), decoded["requestSha256"])
        return {row["caseId"]: row["impact"] for row in decoded["cases"]}

    def test_supported_producer_passes_all_seven_worlds_through_adapter(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "run-candidate"
            command = " ".join(shlex.quote(str(part)) for part in self.runtime)
            path.write_text("#!/bin/sh\nexec " + command + "\n", encoding="utf-8")
            path.chmod(0o700)
            prediction, report = adapter.run(self.suite, self.suite_pin, RELEASE, path,
                                              impact.paired._digest_file(path))
        self.assertEqual("pass", report["status"])
        self.assertEqual(7, len(prediction["cases"]))
        self.assertFalse(report["promotionAuthorized"])
        self.assertEqual([], report["materialRegressions"])

    def test_live_advisory_distinguishes_outage_redundancy_and_missing_evidence(self):
        suite_path = ROOT / "tests/assurance/fnd123/operational-worlds.json"
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "run-candidate"
            path.write_text("#!/bin/sh\nexec " + shlex.join(map(str, self.runtime)) + "\n", encoding="utf-8")
            path.chmod(0o700)
            args = dict(release=RELEASE, suite_path=suite_path, suite_pin=self.suite_pin, adapter=path)
            result = preview.preview_live(**args, adapter_pin=impact.paired._digest_file(path))
            invalid = preview.preview_live(**args, adapter_pin="0" * 64)
        self.assertEqual("no_hold_from_this_check", result["decision"])
        self.assertIs(result["promotionAuthorized"], False)
        rows = {case["caseId"]: (case["decision"], case["reason"]) for case in result["caseAdvisories"]}
        self.assertEqual(("would_hold", "outage_or_safety_hold"), rows["billing-worker-loss"])
        self.assertEqual(("no_hold_from_this_check", "no_hold_from_this_check"), rows["independent-secondary"])
        self.assertEqual(("would_hold", "insufficient_evidence"), rows["unobserved-secondary"])
        self.assertEqual("would_hold", invalid["decision"])
        self.assertIs(invalid["promotionAuthorized"], False)
        self.assertNotIn("caseAdvisories", invalid)

    def test_independent_oracle_agrees_on_generated_monotone_worlds(self):
        rng = random.Random(123)
        cases = []
        expected = {}
        for index in range(32):
            nodes = []
            for number in range(6):
                previous = [node["id"] for node in nodes]
                groups = [rng.sample(previous, rng.randint(1, len(previous)))
                          for _ in range(rng.randint(0, 2))] if previous else []
                nodes.append({"id": str(number), "state": rng.choice(impact.STATES),
                              "critical": rng.choice((False, True)), "requires": groups})
            labels = [node["id"] for node in nodes]
            values = {"nodes": nodes, "removed": rng.sample(labels, rng.randint(0, 2)),
                      "protected": rng.sample(labels, rng.randint(0, 2)),
                      "maxCriticalOutages": rng.randint(0, 6),
                      **{k: rng.choice((False, True, None)) for k in ("preflight", "rollback", "approval")}}
            key = f"world-{index}"
            cases.append({"caseId": key, "inputs": values})
            expected[key] = impact.reference({"id": key, "scenario": "uncertainty", "inputs": values,
                                              "expected": None})
        self.assertEqual(expected, self.predictions(cases))

    def test_unanchored_cycle_is_uncertain_and_removed_dependency_is_definitely_down(self):
        base = {"nodes": [{"id": "consumer", "state": "available", "critical": True, "requires": [["peer"]]},
                          {"id": "peer", "state": "available", "critical": True, "requires": [["consumer"]]}],
                "protected": ["consumer"], "maxCriticalOutages": 0,
                "preflight": True, "rollback": True, "approval": True}
        cases = [{"caseId": "cycle", "inputs": {**base, "removed": []}},
                 {"caseId": "break", "inputs": {**base, "removed": ["peer"]}}]
        self.assertEqual({
            "cycle": {"services": {"consumer": "unknown", "peer": "unknown"},
                      "criticalOutages": [0, 2], "safety": "unknown"},
            "break": {"services": {"consumer": "unavailable", "peer": "unavailable"},
                      "criticalOutages": [2, 2], "safety": "unsafe"},
        }, self.predictions(cases))

    def test_rejects_bad_scope_duplicate_case_and_unmapped_dependencies(self):
        raw_case = self.suite["cases"][0]
        row = {"caseId": raw_case["id"], "inputs": raw_case["inputs"]}
        missing = {"caseId": "missing", "inputs": {**row["inputs"], "removed": ["unmapped"]}}
        cases = [self.request([row], scope="external"), self.request([row, row]),
                 self.request([row, missing]),
                 self.request([row]).replace(b'"schemaVersion":1', b'"schemaVersion":1,"schemaVersion":1')]
        for raw in cases:
            with self.subTest(raw=raw):
                result = self.invoke(raw)
                self.assertEqual(2, result.returncode)
                self.assertEqual(b"", result.stdout)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", required=True, type=Path)
    parser.add_argument("--assembly", required=True, type=Path)
    args = parser.parse_args()
    RuntimeVerification.runtime = [args.dotnet.resolve(strict=True), args.assembly.resolve(strict=True)]
    unittest.main(argv=[sys.argv[0]], verbosity=2)
