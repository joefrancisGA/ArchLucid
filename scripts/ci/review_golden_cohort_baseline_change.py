#!/usr/bin/env python3
"""Produce a review packet for explicit changes to locked golden-cohort expectations."""

import argparse
import json
from pathlib import Path
import re

from assert_golden_cohort_baseline_locked import assert_cohort_locked_no_placeholders

COHORT = "tests/golden-cohort/cohort.json"
FIELDS = ("expectedCommittedManifestSha256", "expectedFindingCategories")
CONSUMERS = {
    FIELDS[0]: ("GoldenCohortSimulatorDriftTests", "assert_golden_cohort_baseline_locked"),
    FIELDS[1]: ("GoldenCohortSimulatorDriftTests", "GoldenCohortCategoryOracleTests"),
}
SHA = re.compile(r"[0-9a-f]{40}")
HASH = re.compile(r"[0-9a-fA-F]{64}")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def text(value):
    return isinstance(value, str) and bool(value.strip())


def validate_inputs(before_path, after_path):
    # Retain the existing lock rule. This companion does not rewrite or re-lock a baseline.
    for path in (before_path, after_path):
        require(not assert_cohort_locked_no_placeholders(path), "both committed cohort inputs must pass the lock check")


def index_cohort(cohort):
    require(isinstance(cohort, dict) and cohort.get("schemaVersion") == 1, "expected golden cohort schema 1")
    cases = cohort.get("items")
    require(isinstance(cases, list) and 0 < len(cases) <= 256, "expected 1–256 named cases")
    indexed = {}
    for case in cases:
        require(isinstance(case, dict) and text(case.get("id")) and case["id"] not in indexed, "missing or duplicate case ID")
        label = case["id"]
        digest = case.get(FIELDS[0])
        categories = case.get(FIELDS[1])
        require(isinstance(digest, str) and HASH.fullmatch(digest), f"{label}: invalid expected committed SHA-256")
        require(isinstance(categories, list) and all(text(value) for value in categories)
                and len(categories) == len(set(categories)), f"{label}: invalid expected categories")
        indexed[label] = {**case, FIELDS[0]: digest.lower(), FIELDS[1]: sorted(categories)}
    return indexed


def review(before, after, declaration, read_contract):
    prior, proposed = index_cohort(before), index_cohort(after)
    require(prior.keys() == proposed.keys(), "case additions or removals require a separate scope review")
    require({k: v for k, v in before.items() if k != "items"} == {k: v for k, v in after.items() if k != "items"},
            "cohort metadata changes require a separate scope review")
    changes = {}
    for label in sorted(prior):
        left, right = prior[label], proposed[label]
        require({k: v for k, v in left.items() if k not in FIELDS} == {k: v for k, v in right.items() if k not in FIELDS},
                f"{label}: non-expectation changes require a separate scope review")
        for field in FIELDS:
            if left[field] != right[field]:
                changes[(label, field)] = (left[field], right[field])

    require(isinstance(declaration, dict) and text(declaration.get("rationale")), "an explicit change rationale is required")
    require(isinstance(declaration.get("base"), str) and SHA.fullmatch(declaration["base"])
            and isinstance(declaration.get("head"), str) and SHA.fullmatch(declaration["head"])
            and declaration["base"] != declaration["head"], "distinct full comparison revisions are required")
    intent = declaration.get("intent")
    require(isinstance(intent, dict) and text(intent.get("path")) and text(intent.get("locator")),
            "a versioned intended-behavior source and locator are required")
    contract = read_contract(declaration["base"], intent["path"])
    require(intent["locator"] in contract, "the intended-behavior locator does not exist at the base revision")
    rows = declaration.get("changes")
    require(isinstance(rows, list) and len(rows) == len(changes) and bool(rows), "declaration and actual expectation changes differ")
    result = []
    seen = set()
    for row in rows:
        require(isinstance(row, dict) and text(row.get("case")) and text(row.get("field")), "invalid declared change")
        key = (row["case"], row["field"])
        require(key in changes and key not in seen, "unexpected or duplicate declared change")
        require(changes[key] == (row.get("before"), row.get("after")), f"{key[0]}: declared before/after differs from the actual snapshots")
        seen.add(key)
        result.append({**row, "affected_checks": CONSUMERS[key[1]]})

    return {"status": "review-required", "base": declaration["base"], "head": declaration["head"],
            "cohort": COHORT, "rationale": declaration["rationale"], "intent": intent,
            "changes": sorted(result, key=lambda row: (row["case"], row["field"]))}


def git_blob(repo, revision, path):
    # Input is read from Git objects only. Do not accept arbitrary filesystem paths.
    from pathlib import PurePosixPath
    import subprocess

    if (not path.startswith("docs/") or "\\" in path or ".." in PurePosixPath(path).parts
            or any(ord(ch) < 32 for ch in path) or str(PurePosixPath(path)) != path):
        raise ValueError("the intended-behavior source must be a tracked documentation path")
    return subprocess.check_output(
        ["git", "-C", str(repo), "show", f"{revision}:{path}"], timeout=10, text=True, stderr=subprocess.DEVNULL,
    )


def main():
    import subprocess

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("declaration", type=Path)
    args = parser.parse_args()
    try:
        declaration = json.loads(args.declaration.read_text(encoding="utf-8"))
        require(isinstance(declaration, dict), "expected a change declaration object")
        prior, proposed = (declaration.get(key) for key in ("base", "head"))
        require(all(isinstance(value, str) and SHA.fullmatch(value) for value in (prior, proposed)), "use full commit SHAs")
        for revision in (prior, proposed):
            commit = subprocess.check_output(
                ["git", "-C", str(args.repo_root), "rev-parse", "--verify", f"{revision}^{{commit}}"],
                text=True, stderr=subprocess.DEVNULL, timeout=10,
            ).strip()
            require(commit == revision, "baseline references must be commit IDs")
        # Use Git objects for both baseline snapshots instead of accepting replaceable working files.
        import tempfile

        with tempfile.TemporaryDirectory() as temp:
            paths = []
            for label, commit in (("base", prior), ("head", proposed)):
                path = Path(temp) / f"{label}.json"
                with path.open("wb") as target:
                    subprocess.run(["git", "-C", str(args.repo_root), "show", f"{commit}:{COHORT}"],
                                   stdout=target, stderr=subprocess.DEVNULL, check=True, timeout=10)
                paths.append(path)
            before, after = (json.loads(path.read_text(encoding="utf-8")) for path in paths)
            index_cohort(before)
            index_cohort(after)
            validate_inputs(*paths)
        packet = review(before, after, declaration, lambda revision, path: git_blob(args.repo_root, revision, path))
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        parser.exit(1, f"Cohort baseline review incomplete: {exc}\n")
    print(json.dumps(packet, indent=2))


if __name__ == "__main__":
    main()
