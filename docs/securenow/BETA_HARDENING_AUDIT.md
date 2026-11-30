# SecureNow beta — non-human hardening audit (#5367)

Planning record for automated and API checks. **Status** in the matrix remains **UNKNOWN** until an operator records an observed run.

## Verification vocabulary

| Term | Meaning | Must not imply |
|------|---------|----------------|
| `AdvisoryGenerated` | Runbook / pattern drafted | Change applied in Azure |
| `ChangeImplemented` | Human attestation of external work | Verified fix without next snapshot |
| `Verified` | Postconditions met on **later** snapshot | Clean status after failed/missing collection |
| `VerificationFailed` | Postconditions not met | Silent downgrade to advisory |

See `ArchLucid.Application.Tests/InfraEvidence/RemediationInstanceVerificationEvaluatorPathTests.cs` and `scripts/ci/tests/test_atomic_remediation_verification.py`.

## Tenant authorization map (API)

| Surface | Endpoint family | Isolation tests |
|---------|-----------------|-----------------|
| Snapshots | `v1/infra-evidence/azure-inventory/...` | `SecureNowSnapshotSeededTenantIsolationTests` |
| Operational findings | `v1/operational-security/findings` | `AuditExportTenantIsolationIntegrationTests` |
| Path inspector | `v1/operational-security/paths` | `scripts/ci/tests/test_tenant_isolation_defense_in_depth.py` |
| Remediation instances | `v1/infra-evidence/remediation-instances` | `RemediationInstanceServiceTests` + SQL provenance tests |
| Audit lineage | audit export APIs | `AuditEvidenceLineageServiceTests` |

**Gap:** cross-workspace lookup wrong-id errors are not centralized in one golden file.

## Performance backlog (record before implementation)

Rows **NFR-04** references `docs/securenow/TECHNICAL_BACKLOG.md` items SN-PERF-11, 13–16, 20–24. No implementation authorized from this audit alone.

## CI workflows (candidate SHA evidence)

| Workflow | Role | Last observed on trunk |
|----------|------|------------------------|
| `ci.yml` | Fast core corset, UI unit | **UNKNOWN** — record run URL + SHA in matrix |
| `securenow-beta-deployment-smoke.yml` | Offline beta smoke + attribution | **UNKNOWN** |
| `commercial-readiness-ten-lane.yml` | Beta evidence structural check | **UNKNOWN** |

Absence of legacy commit statuses is **UNKNOWN**, not PASS.
