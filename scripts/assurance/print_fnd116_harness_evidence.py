#!/usr/bin/env python3
"""Print copy-paste evidence block for FND-116 JSON oracle harness (G-OPS-18 / release notes)."""

from __future__ import annotations

import argparse
import json
import textwrap
from pathlib import Path


def main() -> int:
    parser = argparse.ArgumentParser(description="Summarize pinned FND-116 conflict-gate oracle cases.")
    parser.add_argument(
        "--cases",
        default="tests/assurance/fnd116/conflict-gate-cases.json",
        help="Path to conflict-gate-cases.json",
    )
    parser.add_argument("--workflow-sha", default="<commit-sha>", help="Git SHA for evidence attachment")
    args = parser.parse_args()

    path = Path(args.cases)
    document = json.loads(path.read_text(encoding="utf-8"))
    case_ids = [row["id"] for row in document.get("cases", [])]

    block = textwrap.dedent(
        f"""
        FND-116 conflict gate harness evidence (attach to pilot / RC notes)
        ================================================================

        Oracle file: {path.as_posix()}
        Workflow / commit SHA: {args.workflow_sha}
        Case count: {len(case_ids)}

        Pinned case ids:
        {chr(10).join(f"  - {case_id}" for case_id in case_ids)}

        Spot-check (no SQL):
          dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \\
            --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests'

        SQL pairing when staging is available: tests/assurance/fnd116/SQL_PAIRING.md
        """
    ).strip()

    print(block)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())