#!/usr/bin/env python3
"""FND-221–223 drift guards for SecureNow operator decision follow-ups."""

from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CLOSEOUT = ROOT / "docs" / "assurance" / "FND221_223_ENGINEERING_CLOSEOUT.md"
PLAN = ROOT / "docs" / "assurance" / "SECURENOW_OPERATOR_DECISION_FND_FOLLOWUPS.md"
BACKLOG = ROOT / "docs" / "ACTIVE_TECHNICAL_BACKLOG.md"
CORE_PAIR = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/PostureRiskVisibilityPairReport.cs"
CORE_GAPS = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/VerdictEvidenceGapPanel.cs"
CORE_WEEKLY = ROOT / "ArchLucid.Core/InfraEvidence/OperatorDecisionFollowUp/WeeklyRemediationShortlistReport.cs"


def main() -> int:
    errors: list[str] = []
    required = [CLOSEOUT, PLAN, CORE_PAIR, CORE_GAPS, CORE_WEEKLY]
    for path in required:
        if not path.is_file():
            errors.append(f"missing required file: {path.relative_to(ROOT)}")

    if CLOSEOUT.is_file():
        text = CLOSEOUT.read_text(encoding="utf-8")
        for token in ("FND-221", "FND-222", "FND-223"):
            if token not in text:
                errors.append(f"closeout must mention {token}")

    if BACKLOG.is_file():
        backlog = BACKLOG.read_text(encoding="utf-8")
        if "FND-221" in backlog and "| FND-221 |" in backlog:
            errors.append("active backlog must remove open FND-221 row when engineering is closed")

    if errors:
        for err in errors:
            print(f"ERROR: {err}", file=sys.stderr)
        return 1

    print("FND-221–223 operator decision follow-up guards: OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())