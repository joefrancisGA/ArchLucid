# FND-144 — durable remediation verification (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-144**.

## Delivered in slice 1

- Public contracts for source/deployment/runtime milestone receipts and per-instance status.
- `DurableRemediationVerificationService` reuses internal `DurableRemediationCoverage.Evaluate`.
- API: `POST /v1/infra-evidence/remediation-instances/durable-verification/evaluate` (advisory; `authorizesExecution` false).
- Regressions: `DurableRemediationVerificationServiceTests`.

## Explicitly not claimed

- Persistent receipt ingestion from live rollout pipelines, recurrence-prevention binding, or automatic remediation closure.
- Product-wide event-driven reassessment (**FND-144** remainder).

## Delivered in slice 2

- `durableMilestoneAdvisory` on remediation instance detail (`RemediationInstanceDurableMilestoneReader` over verification JSON + deployment proof readback).

## Next slices (ordered)

1. Bind milestones to remediation instance verify flow and Terraform deployment trace (`TerraformDeploymentPropertyTrace`).
2. Recurrence-prevention and stale-generation rejection in stored instance timelines.