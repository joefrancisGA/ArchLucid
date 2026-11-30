#!/usr/bin/env bash
# Build ArchLucid.Api.Tests and verify OpenAPI v1 and buyer-tier snapshots match CI baselines.
# Same assertion as CI job "openapi-contract-snapshot".
#
# Usage (repo root or any cwd):
#   bash scripts/ci/check_openapi_contract_snapshot.sh
#
# Regenerate snapshot after intentional API changes:
#   ARCHLUCID_UPDATE_OPENAPI_SNAPSHOT=1 bash scripts/ci/check_openapi_contract_snapshot.sh

set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

case "$#:${1:-}" in
  0:)
    BUILD_LOG="$(mktemp)"
    trap 'rm -f "${BUILD_LOG}"' EXIT
    if ! bash scripts/ci/ensure_openapi_contract_build.sh 2>&1 | tee "${BUILD_LOG}"; then
      error_codes="$(grep -oE '(CS|MSB)[0-9]{4}' "${BUILD_LOG}" | sort -u | paste -sd ',' - || true)"
      if [ -z "${error_codes}" ]; then
        error_codes="unclassified"
      fi
      echo "::error title=OpenAPI contract build failed::The OpenAPI snapshot tests were not reached because the contract test project failed to build (${error_codes}). Resolve compiler or restore errors before investigating snapshot drift."
      exit 1
    fi
    ;;
  1:--use-existing-build)
    # Only a caller that already built this same checkout in Release may select this.
    target="$(dotnet msbuild ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -nologo -p:Configuration=Release -getProperty:TargetPath)"
    if [[ -z "$target" || ! -s "$target" ]]; then
      echo "::error title=OpenAPI Release build missing::Compile the API test project in this checkout before requesting build reuse." >&2
      exit 1
    fi
    ;;
  *)
    echo "Usage: $0 [--use-existing-build]" >&2
    exit 2
    ;;
esac

dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj \
  --no-build \
  -c Release \
  --settings test.runsettings \
  --filter "FullyQualifiedName~OpenApiContractSnapshotTests"

# Buyer snapshot is refreshed in a separate step during v1-only baseline updates.
if [ "${ARCHLUCID_UPDATE_OPENAPI_SNAPSHOT:-}" != "1" ]; then
  dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj \
    --no-build \
    -c Release \
    --settings test.runsettings \
    --filter "FullyQualifiedName~OpenApiBuyerContractSnapshotTests"
fi
