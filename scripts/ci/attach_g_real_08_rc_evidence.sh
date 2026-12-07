#!/usr/bin/env bash
# G-REAL-08: attach fresh real-llm-evidence-gate.json to RC readiness bundle (owner-executed).
# Does not call Azure OpenAI — run Invoke-RealLlmEvidenceGate.ps1 first when credentials exist.
#
# Default: non-strict emit (Linux refresh / agent attach). Buyer RC cuts: STRICT_RC=1.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"

GATE_JSON="artifacts/release/real-llm-evidence-gate.json"

if [[ ! -f "$GATE_JSON" ]]; then
  echo "Missing $GATE_JSON — run: pwsh -NoProfile -File scripts/Invoke-RealLlmEvidenceGate.ps1" >&2
  echo "  or: python3 scripts/ci/emit_committed_real_mode_quality_gate.py --json-out $GATE_JSON" >&2
  exit 1
fi

EMIT_ARGS=(-NoProfile -File scripts/Emit-ReleaseReadinessEvidence.ps1)
if [[ "${STRICT_RC:-0}" == "1" ]]; then
  EMIT_ARGS+=(-StrictRc)
  echo "G-REAL-08: STRICT_RC=1 — fail-closed RC signoff artifacts required."
else
  echo "G-REAL-08: non-strict refresh (set STRICT_RC=1 for buyer RC cut)."
fi

emit_ec=0
if ! pwsh "${EMIT_ARGS[@]}"; then
  emit_ec=$?
fi

claim_ec=0
if ! python3 scripts/ci/check_release_real_mode_claim.py; then
  claim_ec=$?
fi

if [[ "${STRICT_RC:-0}" == "1" ]]; then
  if [[ "$emit_ec" -ne 0 ]]; then
    echo "G-REAL-08: emit failed (exit $emit_ec) in STRICT_RC=1 mode." >&2
    exit "$emit_ec"
  fi
  if [[ "$claim_ec" -ne 0 ]]; then
    echo "G-REAL-08: real-mode claim gate failed (exit $claim_ec) in STRICT_RC=1 mode." >&2
    exit "$claim_ec"
  fi
else
  if [[ "$emit_ec" -ne 0 || "$claim_ec" -ne 0 ]]; then
    echo "G-REAL-08: non-strict attach finished (emit=$emit_ec claim=$claim_ec); rollup may be HOLD/WARN — set STRICT_RC=1 for buyer RC cut."
  fi
fi

echo "G-REAL-08: gate artifact present; RC bundle updated under artifacts/release-readiness/"
