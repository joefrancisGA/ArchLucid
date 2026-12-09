"""FND-169: scheduled Stryker matrix matches planner FULL_MATRIX and committed baselines."""

from __future__ import annotations

import re
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

import assert_stryker_score_vs_baseline as checker
import stryker_evidence as evidence
from stryker_pr_plan import FULL_MATRIX

ROOT = Path(__file__).resolve().parents[3]
SCHEDULED = ROOT / ".github/workflows/stryker-scheduled.yml"
BASELINES = Path(checker.__file__).parent / "stryker-baselines.json"


def _parse_scheduled_matrix(text: str) -> list[tuple[str, str]]:
    pairs: list[tuple[str, str]] = []
    for match in re.finditer(r"- label: (\S+)\n\s+config: (\S+)", text):
        pairs.append((match.group(1), match.group(2)))
    return pairs


class StrykerScheduledMatrixTests(unittest.TestCase):
    def test_scheduled_workflow_matches_full_matrix_and_baselines(self) -> None:
        workflow = SCHEDULED.read_text(encoding="utf-8")
        scheduled = _parse_scheduled_matrix(workflow)
        self.assertEqual(len(scheduled), 10)
        self.assertEqual(scheduled, FULL_MATRIX)

        baseline = evidence.read_json(BASELINES.read_bytes())
        labels = {name for name in baseline if not name.startswith("_")}
        self.assertEqual(labels, {label for label, _ in FULL_MATRIX})

        for _label, config in FULL_MATRIX:
            path = ROOT / config
            self.assertTrue(path.is_file(), msg=f"missing config {config}")

    def test_each_config_file_is_referenced_by_matrix(self) -> None:
        referenced = {config for _label, config in FULL_MATRIX}
        for path in sorted(ROOT.glob("stryker-config*.json")):
            if path.name == "stryker-config.json":
                continue
            self.assertIn(
                path.name,
                referenced,
                msg=f"{path.name} exists at repo root but is not in FULL_MATRIX",
            )


if __name__ == "__main__":
    unittest.main()