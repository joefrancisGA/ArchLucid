"""FND-167 reconciliation — inventories, TRX summaries, quarantines, negative controls."""

from __future__ import annotations

from datetime import date
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
CI = ROOT / "scripts" / "ci"
sys.path.insert(0, str(CI))

import fast_core_corset_inventory  # noqa: E402
import reconcile_test_scope as reconcile  # noqa: E402
import ui_unit_vitest_inventory  # noqa: E402
from vstest_trx_summary import parse_trx_report  # noqa: E402

SCOPES = CI / "test_runner_scopes.v1.json"
QUARANTINES = CI / "test_scope_quarantines.v1.json"


def _write_trx(path: Path, *, outcomes: list[tuple[str, str]], definitions: dict[str, tuple[str, str]] | None = None) -> None:
    root = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
    definitions_el = ET.SubElement(root, "TestDefinitions")
    results_el = ET.SubElement(root, "Results")
    defs = definitions or {}
    index = 0
    for test_id, (class_name, method_name) in defs.items():
        unit = ET.SubElement(definitions_el, "UnitTest", id=test_id, name=f"{class_name}.{method_name}")
        ET.SubElement(unit, "TestMethod", className=class_name, name=method_name)
    for class_name, outcome in outcomes:
        index += 1
        test_id = f"id-{index}"
        if test_id not in defs:
            unit = ET.SubElement(definitions_el, "UnitTest", id=test_id, name=f"{class_name}.Method{index}")
            ET.SubElement(unit, "TestMethod", className=class_name, name=f"Method{index}")
        ET.SubElement(results_el, "UnitTestResult", testId=test_id, testName=f"{class_name}.Method{index}", outcome=outcome)
    passed = sum(1 for _, outcome in outcomes if outcome == "Passed")
    summary = ET.SubElement(root, "ResultSummary", outcome="Completed")
    ET.SubElement(
        summary,
        "Counters",
        total=str(len(outcomes)),
        executed=str(len(outcomes)),
        passed=str(passed),
        failed=str(len(outcomes) - passed),
    )
    ET.ElementTree(root).write(path, encoding="unicode")


class TestRunnerReconciliationTests(unittest.TestCase):
    def test_ui_unit_inventory_partition_matches_manifest(self) -> None:
        stats = ui_unit_vitest_inventory.verify_shard_partition()
        self.assertGreater(stats["discovered"], 100)
        self.assertEqual(stats["shards"], 9)

    def test_fast_core_corset_manifest_has_five_shards(self) -> None:
        stats = fast_core_corset_inventory.verify_shard_manifest()
        self.assertEqual(stats["shards"], 5)
        self.assertGreaterEqual(stats["projects"], 20)

    def test_verify_inventories_json_registers_both_scopes(self) -> None:
        payload = reconcile.verify_inventories(SCOPES)
        inventories = payload["inventories"]
        self.assertIn("ui-unit-vitest-shards", inventories)
        self.assertIn("fast-core-corset-shards", inventories)

    def test_zero_test_trx_is_rejected(self) -> None:
        trx = self._temp_trx([])
        with self.assertRaises(ValueError):
            reconcile.reconcile_trx_file("sample", trx, min_executed=1)

    def test_legitimate_scoped_trx_passes(self) -> None:
        trx = self._temp_trx([("ArchLucid.Core.Tests.SampleTests", "Passed")])
        report = reconcile.reconcile_trx_file(
            "sample",
            trx,
            min_executed=1,
            required_test_substrings=("SampleTests",),
        )
        self.assertEqual(report.executed, 1)
        self.assertEqual(report.passed, 1)

    def test_quarantine_requires_replacement_verification_date(self) -> None:
        trx = self._temp_trx([("ArchLucid.Core.Tests.FlakyTests", "Failed")])
        quarantine = self._temp_quarantine(
            [
                {
                    "id": "flaky-1",
                    "scopeId": "sample",
                    "testPattern": "*FlakyTests*",
                    "owner": "qa",
                    "reason": "environmental",
                    "expiresOn": "2099-01-01",
                    "replacementVerification": "scripts/ci/tests/test_test_runner_reconciliation.py",
                }
            ]
        )
        with self.assertRaises(ValueError):
            reconcile.reconcile_trx_file("sample", trx, quarantines_path=quarantine, min_executed=1)

    def test_approved_quarantine_allows_non_pass_when_verified(self) -> None:
        trx = self._temp_trx([("ArchLucid.Core.Tests.FlakyTests", "Failed")])
        quarantine = self._temp_quarantine(
            [
                {
                    "id": "flaky-1",
                    "scopeId": "sample",
                    "testPattern": "*FlakyTests*",
                    "owner": "qa",
                    "reason": "environmental",
                    "expiresOn": "2099-01-01",
                    "replacementVerification": "scripts/ci/tests/test_test_runner_reconciliation.py",
                    "replacementVerifiedOn": "2026-12-01",
                }
            ]
        )
        report = reconcile.reconcile_trx_file("sample", trx, quarantines_path=quarantine, min_executed=1)
        self.assertEqual(report.quarantined, 1)

    def test_expired_quarantine_is_rejected_at_load(self) -> None:
        quarantine = self._temp_quarantine(
            [
                {
                    "id": "expired",
                    "testPattern": "*",
                    "owner": "qa",
                    "reason": "x",
                    "expiresOn": "2020-01-01",
                    "replacementVerification": "x",
                    "replacementVerifiedOn": "2019-01-01",
                }
            ]
        )
        with self.assertRaises(ValueError):
            reconcile.load_quarantines(quarantine, today=date(2026, 12, 9))

    def _temp_trx(self, outcomes: list[tuple[str, str]]) -> Path:
        path = self._work / "sample.trx"
        _write_trx(path, outcomes=outcomes)
        parsed = parse_trx_report(path)
        self.assertEqual(parsed.executed, len(outcomes))
        return path

    def _temp_quarantine(self, rows: list[dict]) -> Path:
        path = self._work / "quarantines.json"
        path.write_text(
            '{"schemaVersion":1,"quarantines":' + __import__("json").dumps(rows) + "}",
            encoding="utf-8",
        )
        return path

    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self._work = Path(temporary.name)


if __name__ == "__main__":
    unittest.main()