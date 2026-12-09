#!/usr/bin/env python3
"""Infer path filters that used to scope script/schema FND workflows.

Pull-request and merge-queue gates now live only in ``.github/workflows/ci.yml``.
This helper still describes which paths a retired FND proof covered. It must not
be used to put ``pull_request`` back on those files.
"""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
WORKFLOWS_DIR = REPO_ROOT / ".github" / "workflows"

# When CI path inference or lane classification changes, re-run script-backed workflows.
CI_FORCE_PATH_PREFIXES: tuple[str, ...] = (
    "scripts/ci/",
)

UNITTEST_PATTERN_RE = re.compile(r"-p\s+['\"]([^'\"]+)['\"]")
RUN_SCRIPT_RE = re.compile(r"\bpython(?:3)?\s+((?:scripts|config)/[\w./-]+\.py)")
REPO_REL_PATH_RE = re.compile(
    r"""parents\[2\]\s*/\s*["']([^"']+)["']|ROOT\s*/\s*["']([^"']+)["']""",
    re.MULTILINE,
)
RULES_PATHS_RE = re.compile(r'"paths"\s*:\s*\[([^\]]+)\]', re.MULTILINE)
QUOTED_PATH_RE = re.compile(r'"([^"]+)"')


def normalize_repo_path(path: str) -> str:
    return path.strip().replace("\\", "/")


def glob_for_path(relative: str) -> str:
    normalized = normalize_repo_path(relative)

    if normalized.endswith("/"):
        return f"{normalized}**"

    if "." in Path(normalized).name:
        return normalized

    return f"{normalized}/**"


def paths_referenced_in_test(test_file: Path) -> set[str]:
    if not test_file.is_file():
        return set()

    text = test_file.read_text(encoding="utf-8")
    found: set[str] = set()

    for left, right in REPO_REL_PATH_RE.findall(text):
        segment = left or right

        if segment:
            found.add(glob_for_path(segment))

    return found


def unittest_patterns_from_workflow(workflow_text: str) -> list[str]:
    return list(dict.fromkeys(UNITTEST_PATTERN_RE.findall(workflow_text)))


def script_paths_from_workflow(workflow_text: str) -> set[str]:
    paths: set[str] = set()

    for match in RUN_SCRIPT_RE.findall(workflow_text):
        paths.add(normalize_repo_path(match))

    return paths


def paths_from_fnd017_rules() -> set[str]:
    rules_path = REPO_ROOT / "config/architecture/fnd017-conformance-rules.json"

    if not rules_path.is_file():
        return set()

    payload = json.loads(rules_path.read_text(encoding="utf-8"))
    found: set[str] = set()

    for rule in payload.get("rules", []):
        for raw in rule.get("paths", []):
            found.add(glob_for_path(str(raw)))

    found.add("config/architecture/fnd017-conformance-rules.json")

    return found


def expand_unittest_pattern(pattern: str) -> list[Path]:
    tests_dir = REPO_ROOT / "scripts/tests"
    return sorted(tests_dir.glob(pattern))


def infer_pull_request_paths(workflow_file: Path) -> list[str]:
    workflow_rel = normalize_repo_path(
        str(workflow_file.relative_to(REPO_ROOT))
    )
    text = workflow_file.read_text(encoding="utf-8")
    paths: set[str] = set()

    paths.add(workflow_rel)

    for prefix in CI_FORCE_PATH_PREFIXES:
        paths.add(f"{prefix}**")

    for pattern in unittest_patterns_from_workflow(text):
        for test_file in expand_unittest_pattern(pattern):
            paths.add(
                normalize_repo_path(str(test_file.relative_to(REPO_ROOT)))
            )
            paths.update(paths_referenced_in_test(test_file))

    for script_path in script_paths_from_workflow(text):
        paths.add(script_path)
        if script_path.endswith(".py"):
            paths.update(paths_referenced_in_test(REPO_ROOT / script_path))

    if "fnd017" in workflow_file.name:
        paths.update(paths_from_fnd017_rules())

    if "fnd015-consolidated" in workflow_file.name:
        paths.update(
            {
                "schemas/**",
                "scripts/tests/test_fnd005_*.py",
                "scripts/tests/test_fnd010_*.py",
                "scripts/tests/test_fnd014_*.py",
                "scripts/tests/test_fnd015_*.py",
                "scripts/tests/test_azure_*.py",
                "scripts/integration/**",
            }
        )

    return sorted(paths)


def pull_request_paths_block(paths: list[str], indent: str = "    ") -> str:
    lines = [f"{indent}paths:"]

    for path in paths:
        lines.append(f'{indent}  - "{path}"')

    return "\n".join(lines)


def workflow_has_pr_paths(workflow_text: str) -> bool:
    lines = workflow_text.splitlines()
    in_block = False

    for line in lines:
        if re.match(r"^  pull_request:\s*$", line):
            in_block = True
            continue

        if not in_block:
            continue

        if line and not line.startswith("    "):
            break

        if re.match(r"^\s+paths:\s*$", line):
            return True

    return False


def eligible_workflows(workflow_names: list[str] | None = None) -> dict[str, list[str]]:
    if workflow_names:
        files = [WORKFLOWS_DIR / Path(name).name for name in workflow_names]
    else:
        files = sorted(WORKFLOWS_DIR.glob("fnd*.yml"))

    result: dict[str, list[str]] = {}

    for workflow_file in files:
        if not workflow_file.is_file():
            continue

        text = workflow_file.read_text(encoding="utf-8")

        if "pull_request:" not in text:
            continue

        if workflow_has_pr_paths(text):
            continue

        if not UNITTEST_PATTERN_RE.search(text):
            continue

        if not re.search(r"branches:\s*\[.*\b(?:master|main)\b", text):
            continue

        result[workflow_file.name] = infer_pull_request_paths(workflow_file)

    return result


def apply_paths_to_workflow(workflow_file: Path, paths: list[str], *, dry_run: bool) -> bool:
    text = workflow_file.read_text(encoding="utf-8")

    if workflow_has_pr_paths(text):
        return False

    lines = text.splitlines()
    out: list[str] = []
    applied = False
    index = 0

    while index < len(lines):
        line = lines[index]
        out.append(line)

        if re.match(r"^  pull_request:\s*$", line):
            index += 1

            while index < len(lines) and lines[index].startswith("    "):
                out.append(lines[index])

                if re.match(r"^\s+branches:\s*\[", lines[index]):
                    for path_line in pull_request_paths_block(paths, indent="    ").splitlines():
                        out.append(path_line)

                    applied = True

                index += 1

            continue

        index += 1

    if not applied:
        return False

    updated = "\n".join(out)

    if text.endswith("\n"):
        updated += "\n"

    if not dry_run:
        workflow_file.write_text(updated, encoding="utf-8")

    return True


def main() -> int:
    parser = argparse.ArgumentParser(description="Infer PR path filters for FND script workflows")
    parser.add_argument(
        "--workflow",
        action="append",
        help="Workflow file under .github/workflows (repeatable). Defaults to eligible fnd*.yml.",
    )
    parser.add_argument("--json", action="store_true", help="Print JSON map workflow->paths")
    parser.add_argument(
        "--write",
        action="store_true",
        help="Insert inferred paths into eligible workflows (idempotent).",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="With --write, print which files would change without writing.",
    )

    args = parser.parse_args()
    result = eligible_workflows(args.workflow)

    if args.write:
        changed = 0

        for name, paths in sorted(result.items()):
            workflow_file = WORKFLOWS_DIR / name

            if apply_paths_to_workflow(workflow_file, paths, dry_run=args.dry_run):
                changed += 1
                print(f"{'would update' if args.dry_run else 'updated'} {name} ({len(paths)} paths)")

        print(f"total {'would change' if args.dry_run else 'changed'}: {changed}")

        return 0

    if args.json:
        print(json.dumps(result, indent=2, sort_keys=True))

        return 0

    for name, paths in sorted(result.items()):
        print(f"# {name}")
        print(pull_request_paths_block(paths))
        print()

    return 0


if __name__ == "__main__":
    raise SystemExit(main())