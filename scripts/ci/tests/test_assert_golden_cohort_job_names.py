"""Self-test for ``scripts/ci/assert_golden_cohort_job_names.py``."""

from __future__ import annotations

import sys
import unittest
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[3]
SCRIPT_DIR = REPO_ROOT / "scripts" / "ci"
sys.path.insert(0, str(SCRIPT_DIR))

from assert_golden_cohort_job_names import (  # noqa: E402
    AUTHORITY_CONTRACT_CASES,
    check_authority_contract_job,
    check_workflow_text,
    nightly_trigger_errors,
)


VALID_WORKFLOW = """\
name: golden-cohort-nightly
concurrency:
  group: golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}
  cancel-in-progress: true
jobs:
  cohort-contract:
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
  cohort-faithfulness-phase-b-warn:
    needs: cohort-contract
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
  cohort-rag-live-model-faithfulness:
    needs: cohort-contract
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
  cohort-simulator-drift:
    needs: cohort-contract
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
  cohort-authority-contract:
    needs: cohort-contract
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
  cohort-real-llm-gate:
    runs-on: ubuntu-latest
  cohort-real-mode-eval-corpus:
    needs: cohort-real-llm-gate
    if: github.event_name != 'pull_request'
    runs-on: ubuntu-latest
"""


class GoldenCohortJobNamesTests(unittest.TestCase):
    def test_real_repo_workflow_passes(self) -> None:
        path = REPO_ROOT / ".github" / "workflows" / "golden-cohort-nightly.yml"
        text = path.read_text(encoding="utf-8")
        errors = check_workflow_text(text)
        errors.extend(nightly_trigger_errors(text))
        self.assertEqual(errors, [])
        ci = (REPO_ROOT / ".github" / "workflows" / "ci.yml").read_text(encoding="utf-8")
        self.assertIn("\n  cohort-real-llm-gate:\n", f"\n{ci}")

    def test_nightly_pull_request_trigger_fails(self) -> None:
        text = "name: golden\non:\n  pull_request:\n    branches: [master]\n  schedule:\n    - cron: '0 6 * * *'\n"
        errors = nightly_trigger_errors(text)
        self.assertTrue(any("must not register pull_request" in error for error in errors))

    def test_fixture_with_pr_skip_on_heavy_jobs_passes(self) -> None:
        errors = check_workflow_text(VALID_WORKFLOW)
        self.assertEqual(errors, [])

    def test_missing_pr_skip_on_heavy_job_fails(self) -> None:
        text = VALID_WORKFLOW.replace(
            "  cohort-simulator-drift:\n    needs: cohort-contract\n    if: github.event_name != 'pull_request'\n",
            "  cohort-simulator-drift:\n    needs: cohort-contract\n",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("cohort-simulator-drift" in item for item in errors))

    def test_pr_skip_in_comment_does_not_count(self) -> None:
        text = VALID_WORKFLOW.replace(
            "  cohort-contract:\n    if: github.event_name != 'pull_request'\n",
            "  cohort-contract:\n    if: always() # github.event_name != 'pull_request'\n",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("cohort-contract" in item for item in errors))

    def test_pr_skip_on_required_gate_fails(self) -> None:
        text = VALID_WORKFLOW.replace(
            "  cohort-real-llm-gate:\n    runs-on: ubuntu-latest\n",
            "  cohort-real-llm-gate:\n    if: github.event_name != 'pull_request'\n    runs-on: ubuntu-latest\n",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("cohort-real-llm-gate" in item for item in errors))

    def test_pr_skip_on_contract_fails(self) -> None:
        text = VALID_WORKFLOW.replace(
            "  cohort-contract:\n    if: github.event_name != 'pull_request'\n",
            "  cohort-contract:\n",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("cohort-contract" in item for item in errors))

    def test_preflight_id_still_rejected(self) -> None:
        text = VALID_WORKFLOW.replace("cohort-real-llm-gate:", "cohort-real-llm-preflight:")
        errors = check_workflow_text(text)
        self.assertTrue(any("preflight" in item for item in errors))

    def test_workflow_name_does_not_satisfy_concurrency_group(self) -> None:
        text = VALID_WORKFLOW.replace(
            "concurrency:\n"
            "  group: golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}\n"
            "  cancel-in-progress: true\n",
            "",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("concurrency" in item for item in errors))

    def test_missing_concurrency_group_fails_even_when_cancel_is_true(self) -> None:
        text = VALID_WORKFLOW.replace(
            "  group: golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}\n",
            "",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("concurrency.group" in item for item in errors))

    def test_job_level_cancel_in_progress_does_not_count(self) -> None:
        text = VALID_WORKFLOW.replace(
            "concurrency:\n"
            "  group: golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}\n"
            "  cancel-in-progress: true\n",
            "concurrency:\n"
            "  group: golden-cohort-${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}\n",
        )
        text = text.replace(
            "  cohort-contract:\n    runs-on: ubuntu-latest\n",
            "  cohort-contract:\n    cancel-in-progress: true\n    runs-on: ubuntu-latest\n",
        )
        errors = check_workflow_text(text)
        self.assertTrue(any("cancel-in-progress" in item for item in errors))

    def test_concurrency_block_allows_comments(self) -> None:
        text = VALID_WORKFLOW.replace(
            "concurrency:\n  group:",
            "concurrency:\n  # queue relief\n  group:",
        )
        errors = check_workflow_text(text)
        self.assertEqual(errors, [])

    def test_crlf_workflow_is_parsed(self) -> None:
        errors = check_workflow_text(VALID_WORKFLOW.replace("\n", "\r\n"))
        self.assertEqual(errors, [])

    def test_authority_contract_job_accepts_the_allowlisted_cases(self) -> None:
        body = _authority_job_body()
        allowlist = "\n".join(AUTHORITY_CONTRACT_CASES) + "\n"
        self.assertEqual(check_authority_contract_job(body, allowlist), [])

    def test_authority_contract_job_rejects_a_missing_case(self) -> None:
        body = _authority_job_body().replace(AUTHORITY_CONTRACT_CASES[0], "")
        allowlist = "\n".join(AUTHORITY_CONTRACT_CASES) + "\n"
        errors = check_authority_contract_job(body, allowlist)
        self.assertTrue(any(AUTHORITY_CONTRACT_CASES[0] in item for item in errors))

    def test_authority_contract_job_rejects_an_unlisted_case(self) -> None:
        body = _authority_job_body()
        errors = check_authority_contract_job(body, "")
        self.assertTrue(any("focused-api-sql-cases.txt" in item for item in errors))

    def test_authority_contract_job_rejects_a_lock_rewrite(self) -> None:
        body = _authority_job_body() + "\n    # golden-cohort lock-baseline --write cohort.json\n"
        allowlist = "\n".join(AUTHORITY_CONTRACT_CASES) + "\n"
        errors = check_authority_contract_job(body, allowlist)
        self.assertTrue(any("Simulator lock" in item for item in errors))


def _authority_job_body() -> str:
    cases = "\n".join(f"          --case {case}" for case in AUTHORITY_CONTRACT_CASES)
    return (
        "  cohort-authority-contract:\n"
        "    if: github.event_name != 'pull_request'\n"
        "    runs-on: ubuntu-latest\n"
        "    steps:\n"
        "      - name: Authority cohort contract\n"
        "        run: exec bash scripts/ci/run_disposable_api_sql_smoke.sh results\n"
        f"{cases}\n"
    )


if __name__ == "__main__":
    unittest.main()
