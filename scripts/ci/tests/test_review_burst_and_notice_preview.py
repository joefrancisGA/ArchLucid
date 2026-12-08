from dataclasses import replace
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "assurance"))

from evaluate_correction_notice import (Materiality, NoticeObligation, ReviewedCorrection, preview_distinct_notices)
from review_burst_capacity import envelope, scenario_ledger


class OfflineRehearsals(unittest.TestCase):
    def test_replay_and_foreign_scope_do_not_collapse_distinct_corrections(self):
        first = ReviewedCorrection(("tenant", "workspace", "project-a"), "correction-1",
                                   Materiality.VERIFIED_MATERIAL, NoticeObligation.RECORDED_NONE, True)
        other = replace(first, scope=("tenant", "workspace", "project-b"))
        expected = {(*first.scope, first.correction_id): "notice-required",
                    (*other.scope, other.correction_id): "notice-required"}
        self.assertEqual(preview_distinct_notices([first, other, first]), expected)
        with self.assertRaises(ValueError):
            preview_distinct_notices([replace(first, scope_verified=False)])

    def test_pending_human_adjudication_blocks_notice_required(self):
        correction = ReviewedCorrection(("tenant", "workspace", "project"), "correction",
                                         Materiality.VERIFIED_MATERIAL, NoticeObligation.RECORDED_NONE, True, True)
        self.assertEqual(preview_distinct_notices([correction]),
                         {("tenant", "workspace", "project", "correction"): "review-required"})

    def test_conflicting_replay_requires_review_even_with_a_recorded_obligation(self):
        first = ReviewedCorrection(("tenant", "workspace", "project"), "correction",
                                   Materiality.VERIFIED_MATERIAL, NoticeObligation.RECORDED_REQUIRED, True)
        other = replace(first, materiality=Materiality.VERIFIED_NO_CHANGE)
        for rows in ([first, other], [other, first]):
            self.assertEqual(list(preview_distinct_notices(rows).values()), ["review-required"])

    def test_human_adjudication_pending_blocks_notice_required(self):
        pending = ReviewedCorrection(
            ("tenant", "workspace", "project"),
            "correction-pending",
            Materiality.VERIFIED_MATERIAL,
            NoticeObligation.RECORDED_NONE,
            True,
            human_adjudication_pending=True,
        )
        self.assertEqual(preview_distinct_notices([pending])[(pending.scope + (pending.correction_id,))], "review-required")

    def test_exercises_each_independent_limit_and_reports_ties(self):
        ledger = scenario_ledger()
        for world, bottleneck, drain in (("baseline", ["worker", "model"], "2"),
                                         ("worker-constrained", ["worker"], "6"),
                                         ("sql-constrained", ["sql"], "4"),
                                         ("model-constrained", ["model"], "4")):
            self.assertEqual(ledger[world]["envelope"]["binding"], bottleneck)
            self.assertEqual(ledger[world]["envelope"]["idealizedDrainMinutes"], drain)
        with self.assertRaises(ValueError):
            envelope(**(ledger["baseline"]["inputs"] | {"active_worker_seconds": 0}))
