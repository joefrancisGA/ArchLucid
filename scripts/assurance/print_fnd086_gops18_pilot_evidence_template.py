#!/usr/bin/env python3
"""Print G-OPS-18 / FND-086 1d pilot evidence block (no credentials)."""

from __future__ import annotations

import argparse
import textwrap


def main() -> int:
    parser = argparse.ArgumentParser(
        description="G-OPS-18 pilot evidence — copy-paste block for release notes (ops).",
    )
    parser.add_argument(
        "--pilot-scope",
        default="<describe isolated subscription / tenant scope>",
    )
    parser.add_argument(
        "--reuse-enabled",
        default="yes",
        choices=("yes", "no"),
        help="EnableDependencyAwareAnalysisReuse only in pilot scope",
    )
    parser.add_argument(
        "--workflow-run-url",
        default="<pr-securenow-restart-rehearsal GitHub Actions run URL>",
    )
    parser.add_argument("--commit-sha", default="<full git sha>")
    args = parser.parse_args()

    body = textwrap.dedent(
        f"""
        G-OPS-18 / FND-086 1d pilot evidence
        ====================================

        - Pilot scope (subscription / feature flag): {args.pilot_scope}
        - EnableDependencyAwareAnalysisReuse: {args.reuse_enabled} only in that scope
        - Worker rehearsal workflow run: {args.workflow_run_url}
        - Commit SHA: {args.commit_sha}
        - FND-116 harness:
            dotnet test ArchLucid.Application.Tests -c Release \\
              --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests'
          (attach TRX or log excerpt)
        - SQL pairing (if run): tests/assurance/fnd116/SQL_PAIRING.md rows + pr-focused-api-sql run URL
        - FND-086 shadow (fixture, optional attach):
            python3 scripts/assurance/verify_incremental_equivalence.py \\
              --case scripts/assurance/regression-evidence/fnd086-new-path.json \\
              --case-sha256 ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843
        - Rollout authorized: false (shadow/fixture only until owner signs separate decision)

        Canonical doc: docs/assurance/FND086_INCREMENTAL_EQUIVALENCE.md
        """,
    ).strip()

    print(body)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())