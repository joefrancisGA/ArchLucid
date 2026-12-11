import json
import subprocess
import sys
import unittest
from pathlib import Path

from scripts.assurance.fnd204_evidence_order_sensitivity_harness import (
    FirstThirdPositionSensitiveStubEvaluator,
    OracleFollowingStubEvaluator,
    build_model_input,
    decisive_ref_from_case,
    place_decisive_record,
    run_fixture,
    serialize_model_input,
    verify_decisive_present,
)


REPO = Path(__file__).resolve().parents[2]
FIXTURE = REPO / "tests" / "assurance" / "fnd204" / "evidence-order-sensitivity-cases.json"
HARNESS = REPO / "scripts" / "assurance" / "fnd204_evidence_order_sensitivity_harness.py"


class Fnd204EvidenceOrderSensitivityTests(unittest.TestCase):
    def setUp(self) -> None:
        self.payload = json.loads(FIXTURE.read_text(encoding="utf-8"))
        self.arch_case = self.payload["cases"][0]
        self.sn_case = self.payload["cases"][1]

    def test_all_positions_include_decisive_record_without_truncation(self) -> None:
        decisive_ref = decisive_ref_from_case(self.arch_case)
        for position in ("beginning", "middle", "end"):
            model_input = build_model_input(self.payload, self.arch_case, position)
            serialized = serialize_model_input(model_input)
            problems = verify_decisive_present(
                serialized,
                self.arch_case["decisiveEvidenceId"],
                decisive_ref,
            )
            self.assertEqual(problems, [], f"position={position}")

    def test_reorder_only_moves_decisive_record(self) -> None:
        records = self.arch_case["evidenceRecords"]
        decisive_id = self.arch_case["decisiveEvidenceId"]
        beginning = place_decisive_record(records, decisive_id, "beginning")
        end = place_decisive_record(records, decisive_id, "end")

        self.assertEqual(beginning[0]["id"], decisive_id)
        self.assertEqual(end[-1]["id"], decisive_id)
        self.assertEqual(
            sorted(row["id"] for row in beginning),
            sorted(row["id"] for row in records),
        )

    def test_oracle_stub_passes_all_positions_and_negative_control(self) -> None:
        report = run_fixture(FIXTURE, evaluator=OracleFollowingStubEvaluator(), evaluator_name="oracle-stub")
        self.assertEqual(report["failedCount"], 0, report)
        for result in report["results"]:
            self.assertFalse(result["positionEffect"], result["caseId"])
            self.assertTrue(result["negativeControl"]["passed"], result["caseId"])

    def test_position_sensitive_stub_reports_position_effect(self) -> None:
        report = run_fixture(
            FIXTURE,
            evaluator=FirstThirdPositionSensitiveStubEvaluator(),
            evaluator_name="position-sensitive-stub",
        )
        self.assertGreaterEqual(report["failedCount"], 1)
        arch = next(row for row in report["results"] if row["caseId"] == self.arch_case["id"])
        self.assertTrue(arch["positionEffect"])
        self.assertEqual(
            arch["applicabilityOwner"],
            "ArchLucid.Application.Governance.RiskExceptionService",
        )

    def test_cli_oracle_stub_exits_zero(self) -> None:
        proc = subprocess.run(
            [sys.executable, str(HARNESS), str(FIXTURE), "--evaluator", "oracle-stub"],
            capture_output=True,
            text=True,
            check=False,
            cwd=str(REPO),
        )
        self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
        payload = json.loads(proc.stdout)
        self.assertEqual(payload["failedCount"], 0)

    def test_securenow_case_independent_oracle_matches_path_authority(self) -> None:
        authority = self.sn_case["pathAnalyzerAuthority"]
        oracle = self.sn_case["independentOracle"]
        self.assertEqual(oracle["decisiveEvidenceReference"], authority["pathId"])


if __name__ == "__main__":
    unittest.main()