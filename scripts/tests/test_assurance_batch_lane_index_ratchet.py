#!/usr/bin/env python3
"""Assurance docs: batch lane table rows in CRITICAL_QUEUE appear in FND_ASSURANCE_AGENT_SLICES summary."""

import re
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
QUEUE = REPO / "docs/assurance/CRITICAL_QUEUE_NEXT_SLICES.md"
INDEX = REPO / "docs/assurance/FND_ASSURANCE_AGENT_SLICES.md"

BATCH_ROW = re.compile(r"cursor/fnd-assurance-batch(\d+)-2916")


class AssuranceBatchLaneIndexRatchetTests(unittest.TestCase):
    def test_queue_batch_branches_listed_in_index_summary(self) -> None:
        queue_text = QUEUE.read_text(encoding="utf-8")
        index_text = INDEX.read_text(encoding="utf-8")

        queue_batches = {int(match.group(1)) for match in BATCH_ROW.finditer(queue_text)}
        index_batches = {int(match.group(1)) for match in BATCH_ROW.finditer(index_text)}

        self.assertGreater(len(queue_batches), 0)
        missing = sorted(queue_batches - index_batches)
        self.assertEqual(missing, [], msg=f"Index missing batch lanes: {missing}")

    def test_current_head_matches_highest_queue_batch(self) -> None:
        queue_text = QUEUE.read_text(encoding="utf-8")
        head_match = re.search(
            r"## Current head \(.*\) — `cursor/fnd-assurance-batch(?P<num>\d+)-2916`",
            queue_text,
        )
        self.assertIsNotNone(head_match, msg="Missing Current head batch pointer")

        head_batch = int(head_match.group("num"))
        lane_sections = re.findall(
            r"## Batch (\d+) lane \(agent-owned\)",
            queue_text,
        )
        self.assertGreater(len(lane_sections), 0)
        self.assertEqual(head_batch, max(int(value) for value in lane_sections))


if __name__ == "__main__":
    unittest.main()