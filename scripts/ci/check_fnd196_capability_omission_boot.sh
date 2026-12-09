#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "$0")/../.." && pwd)"
cd "$root"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj \
  -c Release \
  --filter 'FullyQualifiedName~Fnd196CapabilityOmissionBootProofTests'

bash scripts/ci/check_tb2400_secure_now_compile_boundary.sh