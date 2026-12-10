#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

dotnet test ArchLucid.Architecture.Tests/ArchLucid.Architecture.Tests.csproj \
  -c Release \
  --filter 'FullyQualifiedName~Fnd198VendorNeutralPortRegistrationTests'

python3 scripts/tests/test_fnd198_engineering_closeout_smoke.py