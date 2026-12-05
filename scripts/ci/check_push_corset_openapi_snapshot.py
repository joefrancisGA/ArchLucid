#!/usr/bin/env python3
"""Preserve manual OpenAPI v1 verification without allocating PR/push runners."""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

_PUSH_REL = ".github/workflows/ui-typecheck-on-push.yml"
_CI_REL = ".github/workflows/ci.yml"
_FND011_REL = ".github/workflows/fnd011-http-openapi-verification.yml"
_MANUAL = "github.event_name == 'workflow_dispatch'"
_JOB_NAME = '.NET: OpenAPI v1 contract snapshot (fail-fast)'
_SCRIPT = "check_openapi_contract_snapshot.sh"
_FILTER_EXCLUSION = "FullyQualifiedName!~OpenApiContractSnapshotTests"
_API_TESTS_CSPROJ = "ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj"
_APPLICATION_TESTS_REF = r"..\ArchLucid.Application.Tests\ArchLucid.Application.Tests.csproj"
_ENSURE_BUILD_REL = "scripts/ci/ensure_openapi_contract_build.sh"
_GITHUB_ACTIONS_NUGET_BRANCH = re.compile(
    r"if\s+\[\[\s+-z\s+\"\$\{GITHUB_ACTIONS:-\}\"\s*\]\]\s*;\s*then"
    r"(?P<local>.*?)"
    r"\belse\b"
    r"(?P<ci>.*?)"
    r"\bfi\b",
    re.DOTALL,
)
_EXPORT_NUGET_PACKAGES = re.compile(r"^\s*export\s+NUGET_PACKAGES\s*$", re.MULTILINE)
_UNSET_NUGET_PACKAGES = re.compile(r"^\s*unset\s+NUGET_PACKAGES\b", re.MULTILINE)
_MKDIR_DEFAULT_NUGET = re.compile(
    r"^\s*mkdir\s+-p\s+\"\$\{HOME\}/\.nuget/packages\"\s*$",
    re.MULTILINE,
)
_CACHE_NUGET_REDIRECT = re.compile(
    r"^\s*(?:export\s+)?NUGET_PACKAGES=.*\.cache/nuget-packages",
    re.MULTILINE,
)


def repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def _strip_shell_comments(text: str) -> str:
    """Drop full-line and inline `#` comments so tokens in comments cannot satisfy the guard."""
    lines: list[str] = []

    for raw in text.splitlines():
        if raw.lstrip().startswith("#"):
            continue

        code = raw.split("#", 1)[0].rstrip()

        if code.strip():
            lines.append(code)

    return "\n".join(lines)


def _has_executable_command(block: str, pattern: re.Pattern[str]) -> bool:
    return pattern.search(block) is not None


def collect_github_actions_nuget_cache_errors(script_text: str) -> list[str]:
    """Fail unless the GITHUB_ACTIONS branch keeps the default CLI NuGet folder.

    actions/setup-dotnet cache post-step looks at ~/.nuget/packages. Required
    commands must be executable lines, not full-line or inline comments.
    """
    code = _strip_shell_comments(script_text)
    match = _GITHUB_ACTIONS_NUGET_BRANCH.search(code)

    if match is None:
        return [
            f"{_ENSURE_BUILD_REL}: missing `if [[ -z \"${{GITHUB_ACTIONS:-}}\" ]]; then` / "
            "else / fi branch that keeps the default NuGet folder on GitHub Actions",
        ]

    errors: list[str] = []
    local_block = match.group("local")
    ci_block = match.group("ci")

    if not _has_executable_command(local_block, _EXPORT_NUGET_PACKAGES):
        errors.append(
            f"{_ENSURE_BUILD_REL}: non-Actions branch must `export NUGET_PACKAGES` "
            "under the repo-local .cache folder",
        )

    if not _has_executable_command(ci_block, _UNSET_NUGET_PACKAGES):
        errors.append(
            f"{_ENSURE_BUILD_REL}: GITHUB_ACTIONS branch must `unset NUGET_PACKAGES`",
        )

    if not _has_executable_command(ci_block, _MKDIR_DEFAULT_NUGET):
        errors.append(
            f"{_ENSURE_BUILD_REL}: GITHUB_ACTIONS branch must mkdir "
            "${HOME}/.nuget/packages (setup-dotnet cache post-step)",
        )

    if _has_executable_command(ci_block, _EXPORT_NUGET_PACKAGES) or _has_executable_command(
        ci_block,
        _CACHE_NUGET_REDIRECT,
    ):
        errors.append(
            f"{_ENSURE_BUILD_REL}: GITHUB_ACTIONS branch must not redirect "
            "NUGET_PACKAGES under .cache/nuget-packages",
        )

    return errors



def _jobs_section(text: str) -> str:
    """Return the YAML 'jobs:' section (including the 'jobs:' line), or empty string.

    This is intentionally indentation-agnostic so that harmless YAML reformatting
    does not break guards that inspect workflow structure.
    """
    lines = text.splitlines(True)  # keep line endings
    jobs_re = re.compile(r"^(?P<indent>[ \t]*)jobs:\s*(?:#.*)?$", re.MULTILINE)

    m = jobs_re.search(text)
    if not m:
        return ""

    jobs_start = text.count("\n", 0, m.start())
    jobs_indent = len(m.group("indent").replace("\t", "    "))

    # Collect from the 'jobs:' line until the next top-level (or same-level) key.
    out: list[str] = []
    for i in range(jobs_start, len(lines)):
        line = lines[i]
        out.append(line)

        if i == jobs_start:
            continue

        # Ignore empty/comment lines when looking for section end.
        if not line.strip() or line.lstrip().startswith("#"):
            continue

        leading = re.match(r"^[ \t]*", line)
        indent_len = len((leading.group(0) if leading else "").replace("\t", "    "))

        # Any key at indentation <= jobs: indentation ends the jobs section.
        if indent_len <= jobs_indent and re.match(r"^[ \t]*[^ \t#][^:]*:\s*(?:#.*)?$", line):
            out.pop()  # do not include the next section's key line
            break

    return "".join(out)


def _job(text: str, job_id: str) -> str:
    jobs = _jobs_section(text)
    if not jobs:
        return ""

    # Match unquoted or quoted YAML keys, allow inline comments.
    job_line_re = re.compile(
        rf"(?m)^(?P<indent>[ \t]+)(?:'{re.escape(job_id)}'|\"{re.escape(job_id)}\"|{re.escape(job_id)}):\s*(?:#.*)?$"
    )
    m = job_line_re.search(jobs)
    if not m:
        return ""

    job_indent = m.group("indent")

    # Find the end of this job block: next sibling key at same indentation.
    remainder = jobs[m.end() :]
    end = len(remainder)
    sibling_re = re.compile(rf"(?m)^{re.escape(job_indent)}[^ \t#][^:]*:\s*(?:#.*)?$")
    sib = sibling_re.search(remainder)
    if sib:
        end = sib.start()

    return remainder[:end]


def _needs_job(block: str, job: str) -> bool:
    """Match a named prerequisite in scalar, flow-list, or block-list needs."""
    declaration = re.search(r"(?m)^(?P<indent>[ \t]+)needs:[ \t]*(?P<value>[^#\n]*)(?:#[^\n]*)?$", block)
    if not declaration:
        return False
    value = declaration["value"].strip()
    if value.startswith("[") and value.endswith("]"):
        entries = value[1:-1].split(",")
    elif value:
        entries = [value]
    else:
        indent = declaration["indent"]
        entries = []
        for line in block[declaration.end():].splitlines():
            code = line.split("#", 1)[0].rstrip()
            if not code.strip():
                continue
            item = re.fullmatch(r"[ \t]*-[ \t]+(.+)", code[len(indent):]) if code.startswith(indent) else None
            if not item:
                break
            entries.append(item[1])
    return any(entry.strip().strip("'\"") == job for entry in entries)


def collect_dispatch_errors(*, main_ci: str, push_ci: str, fnd011: str) -> list[str]:
    """Check job-level gating and keep the remaining fast-core and FND-011 checks live."""
    errors: list[str] = []
    for path, workflow in ((_CI_REL, main_ci), (_PUSH_REL, push_ci)):
        snapshot = _job(workflow, "openapi-contract-snapshot")
        if not re.search(r"(?m)^  workflow_dispatch:", workflow):
            errors.append(f"{path}: missing manual trigger")
        if snapshot == "":
            errors.append(f"{path}: missing openapi-contract-snapshot job")
            continue
        if _SCRIPT not in snapshot or _JOB_NAME not in snapshot:
            errors.append(f"{path}: missing dedicated OpenAPI verification or its check name")
        condition = snapshot.split("    steps:", 1)[0]
        if _MANUAL not in condition or "continue-on-error:" in condition:
            errors.append(f"{path}: snapshot job must be manual-only and blocking when run")
    for job_id in ("dotnet-fast-core-build", "dotnet-fast-core-test"):
        block = _job(main_ci, job_id)

        # Be tolerant of YAML refactors: allow both list and inline-array `needs:` syntaxes,
        # and ignore whitespace/newlines inside expressions.
        needs_ok = _needs_job(block, "openapi-contract-snapshot")
        success_ok = re.search(
            r"needs\.openapi-contract-snapshot\.result\s*==\s*['\"]success['\"]",
            block,
        )
        auto_skip_ok = re.search(
            r"\(\(\s*github\.event_name\s*==\s*['\"]pull_request['\"]\s*\|\|\s*github\.event_name\s*==\s*['\"]merge_group['\"]\s*\)\s*&&\s*needs\.openapi-contract-snapshot\.result\s*==\s*['\"]skipped['\"]\s*\)\)",
            block,
        )

        if not (needs_ok and success_ok and auto_skip_ok):
            errors.append(f"{_CI_REL}: {job_id} must allow only the automatic OpenAPI skip")

    if not re.search(r"(?m)^  workflow_dispatch:", fnd011):
        errors.append(f"{_FND011_REL}: missing manual trigger")

    http = _job(fnd011, "http-and-contract")
    invocation = re.search(
        rf"(?m)^      - name: Verify official OpenAPI v1 snapshot\n"
        rf"        if: {re.escape(_MANUAL)}\n"
        rf"        run: bash scripts/ci/{re.escape(_SCRIPT)} --use-existing-build$",
        http,
    )
    if not invocation or http.count(_SCRIPT) != 1:
        errors.append(f"{_FND011_REL}: the snapshot step must run only on manual dispatch")
    if _MANUAL in http.split("    steps:", 1)[0] or any(
        name not in http
        for name in (
            "SecureNowSnapshotTwoTenantHttpTests",
            "SecureNowPersistedTenantHttpTests",
            "SecureNowEnabledPersistedHttpTests",
        )
    ):
        errors.append(f"{_FND011_REL}: keep the SQL-backed tenant checks enabled on PRs")
    return errors


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args(argv)

    root = repo_root()
    push_path = root / _PUSH_REL
    script_path = root / "scripts" / "ci" / _SCRIPT

    errors: list[str] = []

    if not script_path.is_file():
        errors.append(f"missing scripts/ci/{_SCRIPT}")

    if not push_path.is_file():
        errors.append(f"missing {_PUSH_REL}")
    else:
        text = push_path.read_text(encoding="utf-8", errors="replace")

        if "push:" not in text:
            errors.append(f"{_PUSH_REL}: missing on.push trigger")

        if _JOB_NAME not in text:
            errors.append(f"{_PUSH_REL}: missing job name {_JOB_NAME}")

        if _SCRIPT not in text:
            errors.append(f"{_PUSH_REL}: missing {_SCRIPT} invocation")

        if _FILTER_EXCLUSION not in text:
            errors.append(
                f"{_PUSH_REL}: keep OpenAPI snapshot tests out of DOTNET_FAST_CORE_TEST_FILTER "
                f"(dedicated job runs {_SCRIPT})",
            )

        if script_path.is_file() and "ensure_openapi_contract_build.sh" not in script_path.read_text(
            encoding="utf-8",
            errors="replace",
        ):
            errors.append(
                f"scripts/ci/{_SCRIPT}: must compile via ensure_openapi_contract_build.sh "
                "before snapshot compare (regen after a green compile, not against a broken tree)",
            )

    for rel in (_CI_REL, _FND011_REL):
        if not (root / rel).is_file():
            errors.append(f"missing {rel}")
    if all((root / rel).is_file() for rel in (_CI_REL, _PUSH_REL, _FND011_REL)):
        errors.extend(collect_dispatch_errors(
            main_ci=(root / _CI_REL).read_text(encoding="utf-8"),
            push_ci=push_path.read_text(encoding="utf-8"),
            fnd011=(root / _FND011_REL).read_text(encoding="utf-8"),
        ))

    ensure_build = root / _ENSURE_BUILD_REL

    if not ensure_build.is_file():
        errors.append(f"missing {_ENSURE_BUILD_REL}")
    else:
        errors.extend(
            collect_github_actions_nuget_cache_errors(
                ensure_build.read_text(encoding="utf-8", errors="replace"),
            ),
        )

    api_tests = root / _API_TESTS_CSPROJ

    if not api_tests.is_file():
        errors.append(f"missing {_API_TESTS_CSPROJ}")
    elif _APPLICATION_TESTS_REF not in api_tests.read_text(encoding="utf-8", errors="replace"):
        errors.append(
            f"{_API_TESTS_CSPROJ}: must ProjectReference Application.Tests "
            "(OpenAPI Release compile includes Application.Tests; CS8122 there fails snapshot)",
        )

    if errors:
        for error in errors:
            print(error, file=sys.stderr)

        return 1

    print("check_push_corset_openapi_snapshot: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
