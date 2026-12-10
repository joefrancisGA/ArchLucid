#!/usr/bin/env python3
"""Static contract ratchet for FND-200–202 pilot ingress closure assets."""
from __future__ import annotations

import json
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]


def main() -> int:
    errors: list[str] = []
    required = [
        REPO / "tests/assurance/fnd202/closure-regression-oracle-cases.json",
        REPO / "tests/assurance/fnd202/SQL_PAIRING.md",
        REPO / "scripts/ci/run_fnd200_pilot_ingress_sql_verify.sh",
        REPO / "ArchLucid.Persistence.Tests/InfraEvidence/SqlPilotIngressClosureVerificationJsonTests.cs",
        REPO / "ArchLucid.Application.Tests/InfraEvidence/PilotIngress/PilotIngressRemediationInstanceServiceCloseTests.cs",
        REPO / "ArchLucid.Application.Tests/InfraEvidence/PilotIngress/PilotIngressRemediationInstanceServiceVerifyTests.cs",
        REPO / "ArchLucid.Application.Tests/InfraEvidence/PilotIngress/PilotIngressRemediationInMemoryRepositories.cs",
        REPO / "ArchLucid.Application.Tests/InfraEvidence/PilotIngress/PilotIngressTrustedSecureNowCoverageBuilder.cs",
    ]

    for path in required:
        if not path.is_file():
            errors.append(f"missing required file: {path.relative_to(REPO)}")

    oracle = REPO / "tests/assurance/fnd202/closure-regression-oracle-cases.json"
    if oracle.is_file():
        payload = json.loads(oracle.read_text(encoding="utf-8"))
        cases = payload.get("cases", [])
        if len(cases) < 5:
            errors.append("fnd202 oracle must include at least five regression cases")

    if errors:
        print("\n".join(errors), file=sys.stderr)
        return 1

    print("FND-200 pilot ingress contract OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())