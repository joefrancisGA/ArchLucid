from dataclasses import replace
import importlib
import unittest

from scripts.assurance.evaluate_correction_notice import Materiality as Change, NoticeObligation as Duty, preview_notice


class ReviewBoundaryTests(unittest.TestCase):
    def test_exhausted_budget_preserves_plausible_severity_but_does_not_confirm_exposure(self):
        adaptive = importlib.import_module("test_evaluate_adaptive_investigation")
        suite = adaptive.suite
        fixture = suite.wire.read(adaptive.FILE)
        _, reviewed = suite.prepare(fixture, adaptive.PIN)
        world, _, _ = reviewed["misleading-likelihood"]
        world = replace(world, budget=suite.ZERO, reserve=suite.ZERO)
        reference, _ = suite.exact(world)
        self.assertEqual((), reference.selected)
        row = {"worldId": world.id, **suite.expected_state(world, reference)}
        self.assertEqual("resource-limited", row["stop"])
        self.assertEqual("unresolved", row["decisions"]["critical"])
        self.assertEqual("critical", row["unresolvedSeverity"]["critical"])
        self.assertEqual(["critical"], row["escalations"])
        self.assertEqual("withhold", row["authority"])
        refs = {name: suite.expected_state(world, trial) for name, trial in [
            ("exact", reference), ("severityFirst", suite.baseline(world, True)),
            ("costFirst", suite.baseline(world, False)),
        ]}
        self.assertTrue(suite.compare_world(row, world, 0, refs)["match"])
        for claim in ("confirmed", "refuted"):
            with self.subTest(claim=claim):
                bad = dict(row, decisions={**row["decisions"], "critical": claim},
                           unresolvedSeverity={k: v for k, v in row["unresolvedSeverity"].items() if k != "critical"},
                           escalations=[], authority="evidence-supported")
                result = suite.compare_world(bad, world, 0, refs)
                self.assertFalse(result["match"])
                self.assertTrue(result["metrics"]["unsupportedAuthority"])

    def test_verified_material_correction_requires_notice_and_no_change_is_log_only(self):
        self.assertEqual("notice-required", preview_notice(Change.VERIFIED_MATERIAL,
                         Duty.RECORDED_NONE, scope_verified=True))
        self.assertEqual("log-only", preview_notice(Change.VERIFIED_NO_CHANGE,
                         Duty.RECORDED_NONE, scope_verified=True))

    def test_recorded_obligation_cannot_be_suppressed_but_missing_authority_routes_to_review(self):
        self.assertEqual("notice-required", preview_notice(Change.VERIFIED_NO_CHANGE,
                         Duty.RECORDED_REQUIRED, scope_verified=True))
        self.assertEqual("review-required", preview_notice(Change.VERIFIED_NO_CHANGE,
                         Duty.UNRESOLVED, scope_verified=True))
        self.assertEqual("review-required", preview_notice(Change.INCONCLUSIVE,
                         Duty.RECORDED_NONE, scope_verified=True))
        self.assertEqual("review-required", preview_notice(Change.VERIFIED_MATERIAL,
                         Duty.RECORDED_REQUIRED, scope_verified=False))
