"""Guard the demo-video coverage table against the route-traffic template.

Run: python3 -m unittest scripts/ci/tests/test_demo_video_coverage.py
"""

from __future__ import annotations

import sys
import unittest
from pathlib import Path

_REPO_ROOT = Path(__file__).resolve().parents[3]
_CI_DIR = _REPO_ROOT / "scripts" / "ci"

if str(_CI_DIR) not in sys.path:
    sys.path.insert(0, str(_CI_DIR))

from demo_video_coverage import (  # noqa: E402
    CHAPTER_AL_01,
    CHAPTER_SN_01,
    COVERAGE_DOC,
    SCOPE_BUYER_SPINE,
    SCOPE_LATER,
    SCOPE_OUT,
    STATUS_BLOCKED,
    STATUS_GESTURE,
    STATUS_OUT,
    STATUS_UNCOVERED,
    TABLE_END,
    TABLE_START,
    assign_screen,
    coverage_rows,
    load_template_rows,
    render_table,
    replace_table,
)


class DemoVideoCoverageTests(unittest.TestCase):
    def test_archlucid_spine_is_the_finished_package_screens(self) -> None:
        home = assign_screen("/", "Core review")
        reviews = assign_screen("/architecture/reviews", "Core review")
        detail = assign_screen("/architecture/reviews/[reviewId]", "Core review")
        finding = assign_screen(
            "/architecture/reviews/[reviewId]/findings/[findingId]",
            "Core review",
        )

        for screen in (home, reviews, detail, finding):
            self.assertEqual(SCOPE_BUYER_SPINE, screen["scope"])
            self.assertEqual(CHAPTER_AL_01, screen["chapter"])
            self.assertEqual(STATUS_GESTURE, screen["status"])
            self.assertEqual("operator shell", screen["shell"])

    def test_review_tabs_share_the_review_parent_and_stay_uncovered(self) -> None:
        tab = assign_screen("/architecture/reviews/[reviewId]?reviewTab=findings", "Core review")

        self.assertEqual(SCOPE_LATER, tab["scope"])
        self.assertEqual(STATUS_UNCOVERED, tab["status"])
        self.assertEqual("—", tab["chapter"])
        self.assertEqual("/architecture/reviews/[reviewId]", tab["parent"])

    def test_securenow_sample_is_gesture_and_factory_is_blocked(self) -> None:
        sample = assign_screen("/securenow-sample", "Marketing")
        factory = assign_screen("/security/remediation-factory", "Marketing")

        self.assertEqual(CHAPTER_SN_01, sample["chapter"])
        self.assertEqual(STATUS_GESTURE, sample["status"])
        self.assertEqual("marketing shell", sample["shell"])
        self.assertEqual(CHAPTER_SN_01, factory["chapter"])
        self.assertEqual(STATUS_BLOCKED, factory["status"])
        self.assertEqual("SecureNow operator shell", factory["shell"])

    def test_auth_and_internal_are_out_of_demo(self) -> None:
        sign_in = assign_screen("/auth/signin", "Auth")
        catalog = assign_screen("/internal/agent-model-catalog", "Internal")
        explain = assign_screen("/demo/explain", "Marketing")

        self.assertEqual(SCOPE_OUT, sign_in["scope"])
        self.assertEqual(STATUS_OUT, sign_in["status"])
        self.assertEqual("auth flow", sign_in["shell"])
        self.assertEqual(SCOPE_OUT, catalog["scope"])
        self.assertEqual("internal shell", catalog["shell"])
        self.assertEqual(SCOPE_OUT, explain["scope"])
        self.assertEqual("internal shell", explain["shell"])

    def test_unassigned_operator_screen_is_a_later_chapter(self) -> None:
        compare = assign_screen("/compare", "Core review")

        why = assign_screen("/why", "Marketing")
        learning = assign_screen("/why-archlucid", "Learning")

        self.assertEqual(SCOPE_LATER, compare["scope"])
        self.assertEqual(STATUS_UNCOVERED, compare["status"])
        self.assertEqual("operator shell", compare["shell"])
        self.assertEqual("/compare", compare["parent"])
        self.assertEqual("marketing shell", why["shell"])
        self.assertEqual("operator shell", learning["shell"])

    def test_template_ids_are_unique_and_classified_once(self) -> None:
        template = load_template_rows()
        ids = [row["id"] for row in template]
        covered = coverage_rows(template)

        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(sorted(ids), sorted(row["id"] for row in covered))
        self.assertEqual(len(template), len(covered))
        buyer_paths = {row["path"] for row in covered if row["scope"] == SCOPE_BUYER_SPINE}
        self.assertEqual(
            {
                "/",
                "/architecture/reviews",
                "/architecture/reviews/[reviewId]",
                "/architecture/reviews/[reviewId]/findings/[findingId]",
                "/securenow-sample",
                "/security/remediation-factory",
            },
            buyer_paths,
        )

    def test_committed_table_matches_the_generator(self) -> None:
        document = COVERAGE_DOC.read_text(encoding="utf-8")
        expected = replace_table(document, render_table())

        self.assertIn(TABLE_START, document)
        self.assertIn(TABLE_END, document)
        self.assertEqual(expected, document)

    def test_replace_table_rejects_a_document_without_markers(self) -> None:
        with self.assertRaises(ValueError):
            replace_table("# no markers\n", render_table([]))


if __name__ == "__main__":
    unittest.main()
