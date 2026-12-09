#!/usr/bin/env bash
# Record TRX evidence and reconcile FND-170 / FND-148 operational dependency review receipt.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${PATH}"

EVIDENCE_DIR="scripts/assurance/regression-evidence/fnd170-fnd148-evidence"
PLAN="scripts/assurance/regression-evidence/fnd170-fnd148-review-plan.json"
ARTIFACTS="${EVIDENCE_DIR}/artifacts.json"
RECEIPT="scripts/assurance/regression-evidence/fnd170-fnd148-review-receipt.json"
TRX_NAME="fnd170-fnd148-component.trx"
TRX_PATH="${EVIDENCE_DIR}/${TRX_NAME}"

REVISION="$(git rev-parse HEAD^{commit})"
mkdir -p "${EVIDENCE_DIR}"

FILTER='FullyQualifiedName~OperationalDependencyConcentrationTests.Two_alternatives_survive_a_replica_loss_but_not_their_common_dependency|FullyQualifiedName~OperationalDependencyConcentrationTests.Incomplete_topology_preserves_uncertainty_and_foreign_snapshot_is_not_compared'
CMD=(dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore
  --filter "${FILTER}"
  --logger "trx;LogFileName=${TRX_NAME}"
  --results-directory "${EVIDENCE_DIR}")

dotnet build ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release -v q
"${CMD[@]}"

DIGEST="$(sha256sum "${TRX_PATH}" | awk '{print $1}')"
RECORD_CMD_TEXT="${CMD[*]}"

RECORD_CMD="${RECORD_CMD_TEXT}" REVISION="${REVISION}" ARTIFACTS="${ARTIFACTS}" PLAN="${PLAN}" TRX_NAME="${TRX_NAME}" DIGEST="${DIGEST}" python3 - <<'PY'
import json
import os
from pathlib import Path

revision = os.environ["REVISION"]
artifacts = [
    {
        "path": os.environ["TRX_NAME"],
        "sha256": os.environ["DIGEST"],
        "revision": revision,
        "integrated_revision": revision,
        "command": os.environ["RECORD_CMD"],
        "level": "component",
        "attempt": 1,
    }
]
Path(os.environ["ARTIFACTS"]).write_text(json.dumps(artifacts, indent=2) + "\n", encoding="utf-8")
plan = {
    "revision": revision,
    "scope": "fnd170-fnd148-operational-dependency-component-review",
    "consumers": [
        {
            "consumer": "dependency projection and operational evaluator",
            "check": "ArchLucid.Application.Tests.InfraEvidence.OperationalDependencyConcentrationTests.Two_alternatives_survive_a_replica_loss_but_not_their_common_dependency",
            "required_level": "component",
        },
        {
            "consumer": "snapshot binding and incomplete-coverage projection",
            "check": "ArchLucid.Application.Tests.InfraEvidence.OperationalDependencyConcentrationTests.Incomplete_topology_preserves_uncertainty_and_foreign_snapshot_is_not_compared",
            "required_level": "component",
        },
    ],
}
Path(os.environ["PLAN"]).write_text(json.dumps(plan, indent=2) + "\n", encoding="utf-8")
PY

python3 scripts/assurance/reconcile_verification_receipt.py \
  --plan "${PLAN}" \
  --artifacts "${ARTIFACTS}" > "${RECEIPT}"

python3 -c "import json,sys; r=json.load(open('${RECEIPT}')); sys.exit(0 if r.get('status')=='verified' else 1)"
echo "Wrote ${RECEIPT} (revision ${REVISION}, status verified)"