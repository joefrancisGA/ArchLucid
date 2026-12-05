"""Unit tests for check_push_corset_openapi_snapshot.py."""

from __future__ import annotations

import subprocess
import sys
import unittest
from pathlib import Path

_CI_ROOT = Path(__file__).resolve().parents[1]
if str(_CI_ROOT) not in sys.path:
    sys.path.insert(0, str(_CI_ROOT))

import check_push_corset_openapi_snapshot as sut

REPO_ROOT = Path(__file__).resolve().parents[3]

_REVERTED_ALWAYS_CACHE = """#!/usr/bin/env bash
# GITHUB_ACTIONS still mentioned so a token-only guard would pass.
CACHE_ROOT="$ROOT/.cache"
NUGET_PACKAGES="$CACHE_ROOT/nuget-packages"
mkdir -p "$NUGET_PACKAGES"
export NUGET_PACKAGES
"""

_INLINE_COMMENT_REQUIRED_COMMANDS = """#!/usr/bin/env bash
if [[ -z "${GITHUB_ACTIONS:-}" ]]; then
  NUGET_PACKAGES="$CACHE_ROOT/nuget-packages"
  mkdir -p "$NUGET_PACKAGES"
  export NUGET_PACKAGES
else
  : # unset NUGET_PACKAGES; ${HOME}/.nuget/packages
fi
"""


class TestCheckPushCorsetOpenapiSnapshot(unittest.TestCase):
    def test_api_tests_project_references_application_tests(self) -> None:
        csproj = (
            REPO_ROOT / "ArchLucid.Api.Tests" / "ArchLucid.Api.Tests.csproj"
        ).read_text(encoding="utf-8")

        self.assertIn(
            r"..\ArchLucid.Application.Tests\ArchLucid.Application.Tests.csproj",
            csproj,
        )

    def test_guard_passes_on_repo(self) -> None:
        result = subprocess.run(
            [
                sys.executable,
                str(REPO_ROOT / "scripts" / "ci" / "check_push_corset_openapi_snapshot.py"),
            ],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=False,
        )

        self.assertEqual(
            result.returncode,
            0,
            msg=result.stdout + result.stderr,
        )

    def test_openapi_dependency_need_not_be_first(self) -> None:
        main_ci = (REPO_ROOT / sut._CI_REL).read_text(encoding="utf-8")
        push_ci = (REPO_ROOT / sut._PUSH_REL).read_text(encoding="utf-8")
        fnd011 = (REPO_ROOT / sut._FND011_REL).read_text(encoding="utf-8")
        self.assertIn("      - ci-path-lanes\n      - openapi-contract-snapshot", main_ci)
        self.assertEqual(sut.collect_dispatch_errors(main_ci=main_ci, push_ci=push_ci, fnd011=fnd011), [])

    def test_needs_parser_does_not_accept_a_comment_or_a_different_job(self) -> None:
        cases = (
            ("    needs: [gitleaks, 'openapi-contract-snapshot']", True),
            ("    needs: openapi-contract-snapshot", True),
            ("    needs:\n      - gitleaks\n      - openapi-contract-snapshot # required", True),
            ("    needs: [openapi-contract-snapshot-shadow]", False),
            ("    needs:\n      - gitleaks # openapi-contract-snapshot", False),
            ("    needs:\n      - gitleaks\n    steps:\n      - run: openapi-contract-snapshot", False),
        )
        for block, expected in cases:
            with self.subTest(block=block):
                self.assertEqual(sut._needs_job(block, "openapi-contract-snapshot"), expected)

    def test_automatic_openapi_or_manual_skip_regression_fails(self) -> None:
        main_ci = (REPO_ROOT / sut._CI_REL).read_text(encoding="utf-8")
        push_ci = (REPO_ROOT / sut._PUSH_REL).read_text(encoding="utf-8")
        fnd011 = (REPO_ROOT / sut._FND011_REL).read_text(encoding="utf-8")
        cases = (
            (main_ci, push_ci.replace(sut._MANUAL, "true"), fnd011, "snapshot job"),
            (main_ci, push_ci, fnd011.replace(sut._MANUAL, "true"), "snapshot step"),
            (
                main_ci.replace(
                    "|| github.event_name == 'merge_group') && needs.openapi-contract-snapshot.result == 'skipped'",
                    ") && needs.openapi-contract-snapshot.result == 'skipped'",
                ),
                push_ci,
                fnd011,
                "automatic OpenAPI skip",
            ),
            (main_ci, push_ci, fnd011.replace("SecureNowSnapshotTwoTenantHttpTests", "NoSuchTest"),
             "SQL-backed tenant checks"),
        )
        for main, push, http, expected in cases:
            with self.subTest(expected=expected):
                self.assertTrue(any(
                    expected in error for error in sut.collect_dispatch_errors(
                        main_ci=main, push_ci=push, fnd011=http
                    )
                ))

    def test_github_actions_nuget_cache_branch_is_required(self) -> None:
        script = (
            REPO_ROOT / "scripts" / "ci" / "ensure_openapi_contract_build.sh"
        ).read_text(encoding="utf-8")

        self.assertEqual(sut.collect_github_actions_nuget_cache_errors(script), [])

    def test_comment_only_github_actions_token_does_not_pass(self) -> None:
        errors = sut.collect_github_actions_nuget_cache_errors(_REVERTED_ALWAYS_CACHE)

        self.assertTrue(
            errors,
            msg="reverted .cache NUGET_PACKAGES redirect must fail even when GITHUB_ACTIONS remains in a comment",
        )
        self.assertTrue(
            any("GITHUB_ACTIONS" in error for error in errors),
            msg=errors,
        )

    def test_inline_comment_required_commands_do_not_pass(self) -> None:
        errors = sut.collect_github_actions_nuget_cache_errors(_INLINE_COMMENT_REQUIRED_COMMANDS)

        self.assertTrue(
            errors,
            msg="required unset/mkdir commands in an inline comment must not satisfy the guard",
        )
        self.assertTrue(
            any("unset NUGET_PACKAGES" in error for error in errors),
            msg=errors,
        )
        self.assertTrue(
            any(".nuget/packages" in error for error in errors),
            msg=errors,
        )


if __name__ == "__main__":
    unittest.main()
