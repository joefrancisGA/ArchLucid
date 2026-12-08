#!/usr/bin/env python3
"""Bounded SecureNow Evidence Lab SQL catalog CLI.

Uses ARCHLUCID_SQL_TEST as a server/authentication template. Shared replay tests
migrate the configured persistence test catalog; disposable-catalog tests create
and drop an exclusive ArchLucidPersistenceTest_* database per run.

Does not access Azure, mutate production SQL, or bypass skipped-test honesty.
"""
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
from pathlib import Path

SCHEMA = "securenow.evidence-lab.sql-catalog.v1"
ENV_TEMPLATE = "ARCHLUCID_SQL_TEST"
CATALOG_KEYS = ("initial catalog", "database")
SAFE_TEMPLATE_CATALOGS = frozenset({"", "master"})
BLOCKED_CATALOG_MARKERS = ("production", "customer", "prod_")
REPO_ROOT = Path(__file__).resolve().parents[2]
PERSISTENCE_TESTS = REPO_ROOT / "ArchLucid.Persistence.Tests" / "ArchLucid.Persistence.Tests.csproj"

_QUESTION_REPLAY_FILTER = (
    "Category=SqlServerContainer&"
    "FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests"
)
_DISPOSABLE_COORDINATOR_FILTER = (
    "Category=SqlServerContainer&"
    "Category=SqlServerDisposableCatalog&"
    "FullyQualifiedName~SecureNowFullCoordinatorSqlReplayTests"
)


def _parse_catalog(connection_string: str) -> str:
    normalized = connection_string.strip()
    if not normalized:
        raise ValueError("Connection string is empty.")
    parts = normalized.split(";")
    for part in parts:
        if "=" not in part:
            continue
        key, value = part.split("=", 1)
        if key.strip().lower() in CATALOG_KEYS:
            return value.strip()
    return ""


def validate_template(connection_string: str) -> dict:
    catalog = _parse_catalog(connection_string)
    lowered = catalog.lower()
    violations: list[str] = []

    for marker in BLOCKED_CATALOG_MARKERS:
        if marker in lowered:
            violations.append(f"catalog must not contain {marker!r}")

    if catalog and lowered not in SAFE_TEMPLATE_CATALOGS and "test" not in lowered:
        violations.append(
            "catalog must contain 'test' (case-insensitive) unless it is master or omitted "
            "(disposable-catalog tests still create ArchLucidPersistenceTest_* catalogs)"
        )

    ok = not violations
    return {
        "schema": SCHEMA,
        "catalog": catalog or None,
        "ok": ok,
        "violations": violations,
    }


def resolve_template(explicit: str | None) -> str:
    value = (explicit or os.environ.get(ENV_TEMPLATE) or "").strip()
    if not value:
        raise ValueError(
            f"Set {ENV_TEMPLATE} or pass --connection-template with a non-production SQL template."
        )
    return value


def run_dotnet_test(test_filter: str, configuration: str, extra_env: dict[str, str]) -> int:
    if not PERSISTENCE_TESTS.is_file():
        raise FileNotFoundError(f"Missing test project: {PERSISTENCE_TESTS}")

    environment = {
        key: val
        for key, val in os.environ.items()
        if key
        in {
            "PATH",
            "HOME",
            "DOTNET_ROOT",
            "DOTNET_ROOT_X64",
            "LD_LIBRARY_PATH",
            "TMPDIR",
            "TMP",
            "TEMP",
            ENV_TEMPLATE,
        }
    }
    environment.update(extra_env)
    environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
    environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1"

    completed = subprocess.run(
        [
            "dotnet",
            "test",
            str(PERSISTENCE_TESTS),
            "-c",
            configuration,
            "--filter",
            test_filter,
            "-v",
            "minimal",
            "--nologo",
        ],
        cwd=REPO_ROOT,
        env=environment,
        check=False,
    )
    return int(completed.returncode)


def cmd_validate_template(args: argparse.Namespace) -> int:
    template = resolve_template(args.connection_template)
    report = validate_template(template)
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps(report, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    if not report["ok"]:
        for item in report["violations"]:
            print(f"evidence-lab-sql-catalog: {item}", file=sys.stderr)
        return 2
    print(json.dumps(report, indent=2, sort_keys=True))
    return 0


def cmd_run_question_replay(args: argparse.Namespace) -> int:
    template = resolve_template(args.connection_template)
    report = validate_template(template)
    if not report["ok"]:
        for item in report["violations"]:
            print(f"evidence-lab-sql-catalog: {item}", file=sys.stderr)
        return 2
    code = run_dotnet_test(_QUESTION_REPLAY_FILTER, args.configuration, {ENV_TEMPLATE: template})
    if code != 0:
        print(
            "evidence-lab-sql-catalog: dotnet test failed "
            "(skipped SQL tests are not a passing disposable proof).",
            file=sys.stderr,
        )
    return code


def cmd_run_disposable_coordinator(args: argparse.Namespace) -> int:
    template = resolve_template(args.connection_template)
    report = validate_template(template)
    if not report["ok"]:
        for item in report["violations"]:
            print(f"evidence-lab-sql-catalog: {item}", file=sys.stderr)
        return 2
    code = run_dotnet_test(_DISPOSABLE_COORDINATOR_FILTER, args.configuration, {ENV_TEMPLATE: template})
    if code != 0:
        print(
            "evidence-lab-sql-catalog: dotnet test failed "
            "(skipped SQL tests are not a passing disposable proof).",
            file=sys.stderr,
        )
    return code


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description="SecureNow Evidence Lab — SQL catalog validation and scoped dotnet replay.",
    )
    sub = parser.add_subparsers(dest="command", required=True)

    def add_template_flags(target: argparse.ArgumentParser) -> None:
        target.add_argument(
            "--connection-template",
            help=f"ADO.NET template (defaults to ${ENV_TEMPLATE}).",
        )

    validate = sub.add_parser(
        "validate-template",
        help="Fail closed when the template catalog looks like production or lacks a Test marker.",
    )
    add_template_flags(validate)
    validate.add_argument("--json-out", type=Path, help="Optional path to write the validation report.")
    validate.set_defaults(handler=cmd_validate_template)

    replay = sub.add_parser(
        "run-question-replay",
        help="Run SecureNowSqlOfflineQuestionReplayTests via the persistence SQL fixture.",
    )
    add_template_flags(replay)
    replay.add_argument("-c", "--configuration", default="Release")
    replay.set_defaults(handler=cmd_run_question_replay)

    disposable = sub.add_parser(
        "run-disposable-coordinator",
        help="Run SecureNowFullCoordinatorSqlReplayTests on an exclusive disposable catalog.",
    )
    add_template_flags(disposable)
    disposable.add_argument("-c", "--configuration", default="Release")
    disposable.set_defaults(handler=cmd_run_disposable_coordinator)

    return parser


def main(argv: list[str] | None = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        return int(args.handler(args))
    except (ValueError, FileNotFoundError, OSError) as ex:
        print(f"evidence-lab-sql-catalog: {ex}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())