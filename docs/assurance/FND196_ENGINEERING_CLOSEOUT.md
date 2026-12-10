# FND-196 engineering closeout — capability omission boot proof

**Status:** Engineering complete (2026-12-09). **ACTIVE row removed (2026-12-09).** Review: [`MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md).

## Shipped

| Area | Evidence |
| --- | --- |
| Boot-proof composition | `AddArchLucidThreeCapabilityBootProofServices` (platform + infra-evidence + governance only; flag `ArchLucid:Composition:AuthorityCapabilityOmitted`) |
| DI adapters (boot proof only) | `AuthorityOmissionBootProofAdapterRegistrar` + omission stubs when authority run registration is skipped |
| Tests | `Fnd196CapabilityOmissionBootProofTests` — `ValidateOnBuild` service provider and `GET /health/live` via TestServer |
| CI | `scripts/ci/check_fnd196_capability_omission_boot.sh`, workflow `.github/workflows/fnd196-capability-omission-boot.yml` |
| Negative control (unchanged) | `scripts/ci/check_tb2400_secure_now_compile_boundary.sh` — `ArchLucid.Application.Runs` reference and `AddAuthorityCapability` rejected at compile time |

## Scope boundaries

- **Not** production `AddArchLucidApplicationServices` behavior; production hosts must leave `AuthorityCapabilityOmitted` unset/false.
- **No** second production Container App, Terraform worker, or catalog split (**FND-197**).
- Authority orchestration entry points registered in boot proof mode throw `NotSupportedException` if invoked.

## Commands

```bash
bash scripts/ci/check_fnd196_capability_omission_boot.sh
python3 scripts/tests/test_fnd196_engineering_closeout_smoke.py
```