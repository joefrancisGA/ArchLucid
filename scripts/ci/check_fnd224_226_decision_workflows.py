#!/usr/bin/env python3
"""FND-224–FND-226 drift guards for SecureNow decision-to-verification workflows."""

from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance/FND224_226_ENGINEERING_CLOSEOUT.md"
PLAN = ROOT / "docs" / "assurance/SECURENOW_DECISION_WORKFLOWS_FND_PLAN.md"
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CORE_224 = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/PreChangeSecurityConsequenceCard.cs"
CORE_225 = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/EvidenceLinkedCombinedRiskCase.cs"
CORE_226 = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/RepeatableScopedEvidenceCheck.cs"


def main() -> int:
    errors: list[str] = []
    required = [CLOSEOUT, PLAN, CORE_224, CORE_225, CORE_226]
    for path in required:
        if not path.is_file():
            errors.append(f"missing required file: {path.relative_to(ROOT)}")

    if CLOSEOUT.is_file():
        text = CLOSEOUT.read_text(encoding="utf-8")
        for token in ("FND-224", "FND-225", "FND-226"):
            if token not in text:
                errors.append(f"closeout must mention {token}")

    if BACKLOG.is_file():
        backlog = BACKLOG.read_text(encoding="utf-8")
        for row_id in ("FND-224", "FND-225", "FND-226"):
            if f"| {row_id} |" in backlog:
                errors.append(f"active backlog must remove open {row_id} row when engineering is closed")

    if errors:
        for err in errors:
            print(f"ERROR: {err}", file=sys.stderr)
        return 1

    print("FND-224–FND-226 decision workflow guards: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())