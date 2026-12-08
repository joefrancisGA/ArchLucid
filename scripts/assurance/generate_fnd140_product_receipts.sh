#!/usr/bin/env bash
# Generate four FND-140 product receipts from pinned waiver-worlds requests (stdin/stdout CLI).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"

SUITE="${SUITE:-tests/assurance/fnd140/waiver-worlds.json}"
SUITE_PIN="${SUITE_PIN:-53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931}"
REVISION="${REVISION:-$(git rev-parse HEAD)}"
HARNESS=(python3 scripts/assurance/evaluate_conditional_risk_acceptance.py
  --suite "$SUITE" --suite-sha256 "$SUITE_PIN" --release-sha "$REVISION")
PROJECT=scripts/assurance/fnd140-conditional-receipt/ArchLucidConditionalRiskReceipt.csproj
OUT_DIR="${OUT_DIR:-$ROOT/.fnd140-receipts}"

dotnet build "$PROJECT" -c Release -p:EngineRevision="$REVISION" >/dev/null
DLL="$ROOT/scripts/assurance/fnd140-conditional-receipt/bin/Release/net10.0/ArchLucidConditionalRiskReceipt.dll"
mkdir -p "$OUT_DIR"

for product in ArchLucid SecureNow; do
  for mode in full incremental; do
    "${HARNESS[@]}" request --product "$product" --mode "$mode" \
      | dotnet "$DLL" "$SUITE_PIN" "$product" \
      >"$OUT_DIR/$product-$mode-receipt.json"
  done
done

echo "Receipts written under $OUT_DIR"