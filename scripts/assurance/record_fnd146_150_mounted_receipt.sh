#!/usr/bin/env bash
# Record TRX evidence and reconcile fnd146-150 mounted review receipt (developer/CI helper).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${PATH}"

EVIDENCE_DIR="scripts/assurance/regression-evidence/fnd146-150-evidence"
PLAN="scripts/assurance/regression-evidence/fnd146-150-mounted-review-plan.json"
ARTIFACTS="${EVIDENCE_DIR}/artifacts.json"
RECEIPT="scripts/assurance/regression-evidence/fnd146-150-mounted-review-receipt.json"
TRX_NAME="fnd146-150-mounted.trx"
TRX_PATH="${EVIDENCE_DIR}/${TRX_NAME}"

REVISION="$(git rev-parse HEAD^{commit})"
mkdir -p "${EVIDENCE_DIR}"

FILTER='FullyQualifiedName~RemediationSecondOrderWorkbenchHttpTests|FullyQualifiedName~SignedReviewedSecondOrderPlanningSourceTests.Valid_attestation_deserializes_review'
CMD=(dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --no-restore
  --filter "${FILTER}"
  --logger "trx;LogFileName=${TRX_NAME}"
  --results-directory "${EVIDENCE_DIR}")

dotnet build ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release -v q
"${CMD[@]}"
RECORD_CMD_TEXT="${CMD[*]}"

DIGEST="$(sha256sum "${TRX_PATH}" | awk '{print $1}')"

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
        "level": "mounted",
        "attempt": 1,
    }
]
Path(os.environ["ARTIFACTS"]).write_text(json.dumps(artifacts, indent=2) + "\n", encoding="utf-8")
plan = json.loads(Path(os.environ["PLAN"]).read_text(encoding="utf-8"))
plan["revision"] = revision
Path(os.environ["PLAN"]).write_text(json.dumps(plan, indent=2) + "\n", encoding="utf-8")
PY

python3 scripts/assurance/reconcile_verification_receipt.py \
  --plan "${PLAN}" \
  --artifacts "${ARTIFACTS}" > "${RECEIPT}"

python3 -c "import json,sys; r=json.load(open('${RECEIPT}')); sys.exit(0 if r.get('status')=='verified' else 1)"
echo "Wrote ${RECEIPT} (revision ${REVISION}, status verified)"