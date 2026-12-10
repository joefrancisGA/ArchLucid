#!/usr/bin/env bash
# Pin FND-162 C# product investigation receipts for ArchLucid and SecureNow.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${PATH}"

SUITE="tests/assurance/fnd162/investigation-worlds.json"
PIN="de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9"
REV="$(git rev-parse HEAD^{commit})"
OUT="scripts/assurance/regression-evidence/fnd162-product-receipts"
PROJECT="scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj"

dotnet build "$PROJECT" -c Release -v q
mkdir -p "$OUT"
export FND162_SUITE="$SUITE"

for PRODUCT in ArchLucid SecureNow; do
  python3 scripts/assurance/evaluate_adaptive_investigation.py \
    --suite "$SUITE" --suite-sha256 "$PIN" --release-sha "$REV" request --product "$PRODUCT" \
    | dotnet run -c Release --no-build --project "$PROJECT" -- --product-receipt "$PRODUCT" \
    > "$OUT/${PRODUCT}-investigation-receipt.json"
done

python3 scripts/ci/tests/test_fnd162_csharp_product_receipt.py -v
echo "Recorded FND-162 product receipts at revision $REV"