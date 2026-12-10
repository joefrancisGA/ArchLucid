# FND-145 engineering closeout — systemic cause and durable remediation assurance

**Status:** Engineering **closed** for the offline regression gate (2026-12-09). Maps to **FND-145**; consumes synthetic worlds exercised by **FND-141**–**FND-144** product integrations only through pinned receipts, not live causal graph builders.

## Shipped

| Area | Evidence |
| --- | --- |
| Reviewed worlds | `tests/assurance/fnd145/systemic-worlds.json`, `optimizer-inputs.json` |
| Independent Python oracle | `scripts/assurance/evaluate_systemic_remediation.py` |
| Native optimizer parity | `SystemicRemediationPortfolioAssuranceTests` |
| CI | `.github/workflows/fnd145-systemic-remediation.yml` (`workflow_dispatch`); full PR matrix remains `ci.yml` |
| Contract tests | `scripts/ci/tests/test_evaluate_systemic_remediation.py` |

## Verification

```bash
python3 -m unittest discover -s scripts/ci/tests -p test_evaluate_systemic_remediation.py -v
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SystemicRemediationPortfolioAssuranceTests'
python3 scripts/tests/test_fnd145_engineering_closeout_smoke.py
```

## Out of scope

- Live FND-141–144 integrated receipts from production graph builders (owner promotion evidence).
- End-to-end deployment or Terraform mutation authorization.
- SecureNow product receipt lanes beyond the shared ArchLucid optimizer harness (extend worlds when product contracts change).