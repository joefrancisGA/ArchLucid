#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

python3 -m unittest discover -s scripts/tests -p 'test_fnd200_evidence_schemas.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd204_pilot_harness.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd204_evidence_order_sensitivity.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd204_verbosity_bias.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd206_cross_verifier_checkpoint_reconcile.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd205_omission_oracle.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_fnd200_pilot_ingress_contract.py' -v
chmod +x scripts/ci/run_fnd200_pilot_ingress_sql_verify.sh
bash scripts/ci/run_fnd200_pilot_ingress_sql_verify.sh

export PATH="${HOME}/.dotnet:${PATH}"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~ArchLucid.Application.Tests.InfraEvidence.PilotIngress' \
  -v minimal