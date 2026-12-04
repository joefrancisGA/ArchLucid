from copy import deepcopy
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

from review_golden_cohort_baseline_change import COHORT, review


class GoldenCohortBaselineReviewTests(unittest.TestCase):
    def setUp(self):
        self.before = {"schemaVersion": 1, "items": [{
            "id": "gc01", "title": "Fixture", "expectedCommittedManifestSha256": "a" * 64,
            "expectedFindingCategories": ["Compliance"],
        }]}
        self.after = deepcopy(self.before)
        self.after["items"][0]["expectedFindingCategories"] = ["Compliance", "Data"]
        self.declaration = {
            "base": "1" * 40, "head": "2" * 40, "rationale": "Record data findings under the intended behavior.",
            "intent": {"path": "docs/contract.md", "locator": "Record data findings"},
            "changes": [{"case": "gc01", "field": "expectedFindingCategories",
                         "before": ["Compliance"], "after": ["Compliance", "Data"]}],
        }

    def verify(self):
        def read_contract(rev, path):
            self.assertEqual(("1" * 40, "docs/contract.md"), (rev, path))
            return "# Record data findings explicitly"
        return review(self.before, self.after, self.declaration, read_contract)

    def test_reconciles_a_material_change_but_does_not_approve_it(self):
        output = self.verify()
        self.assertEqual("review-required", output["status"])
        self.assertEqual(("GoldenCohortSimulatorDriftTests", "GoldenCohortCategoryOracleTests"),
                         output["changes"][0]["affected_checks"])

    def test_missing_justification_or_unpinned_contract_is_rejected(self):
        self.declaration["rationale"] = " "
        with self.assertRaisesRegex(ValueError, "rationale"):
            self.verify()
        self.declaration["rationale"] = "Explain the required behavior."
        self.declaration["intent"]["locator"] = "Wrong rule"
        with self.assertRaisesRegex(ValueError, "locator"):
            self.verify()

    def test_mislabeled_or_additional_expectation_changes_are_rejected(self):
        self.declaration["changes"][0]["after"] = ["Data"]
        with self.assertRaisesRegex(ValueError, "before/after"):
            self.verify()
        self.after["items"][0]["expectedCommittedManifestSha256"] = "c" * 64
        with self.assertRaisesRegex(ValueError, "expectation changes differ"):
            self.verify()

    def test_case_membership_change_is_not_smuggled_in_as_an_expectation_update(self):
        row = deepcopy(self.after["items"][0])
        row["id"] = "new-case"
        self.after["items"].append(row)
        with self.assertRaisesRegex(ValueError, "additions or removals"):
            self.verify()


    def test_cli_reads_the_pinned_commits_not_the_worktree(self):
        with tempfile.TemporaryDirectory() as folder:
            repo = Path(folder)

            def git(*args):
                return subprocess.check_output(
                    ["git", "-C", str(repo), "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                     "-c", "commit.gpgsign=false", *args], text=True, stderr=subprocess.DEVNULL,
                ).strip()

            git("init", "-q")
            cohort = repo / COHORT
            cohort.parent.mkdir(parents=True)
            contract = repo / self.declaration["intent"]["path"]
            contract.parent.mkdir()
            contract.write_text("# Record data findings explicitly", encoding="utf-8")
            cohort.write_text(json.dumps(self.before), encoding="utf-8")
            git("add", ".")
            git("commit", "-qm", "base fixture")
            self.declaration["base"] = git("rev-parse", "HEAD")
            cohort.write_text(json.dumps(self.after), encoding="utf-8")
            git("add", COHORT)
            git("commit", "-qm", "head fixture")
            self.declaration["head"] = git("rev-parse", "HEAD")
            cohort.write_text("replaced worktree content", encoding="utf-8")
            declaration = repo / "declaration.json"
            declaration.write_text(json.dumps(self.declaration), encoding="utf-8")
            script = Path(__file__).with_name("review_golden_cohort_baseline_change.py")
            packet = subprocess.check_output(
                [sys.executable, str(script), "--repo-root", str(repo), str(declaration)], text=True,
            )
            self.assertEqual("review-required", json.loads(packet)["status"])
