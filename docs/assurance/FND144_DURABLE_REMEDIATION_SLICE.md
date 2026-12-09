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

## Delivered in slice 3

- Verify flow enriches `verificationResultJson` with `durableMilestone` evaluation (`RemediationInstanceVerifyDurableMilestoneEnricher`).
- Instance detail reader prefers persisted milestone block when present.

## Delivered in slice 4

- `terraformDeploymentTraceAdvisory` on remediation instance detail via `RemediationInstanceTerraformDeploymentTraceReader` + internal `TerraformDeploymentPropertyTrace`.

## Delivered in slice 5

- Multi-instance timeline advisory gaps on evaluate API (`recurrence_superseding_deployment`, ambiguous deployment/observation).
- `inventoryObservedAllowBlobPublicAccess` on Terraform trace advisory from verification snapshot `resources.json`.

## Delivered in slice 6

- Verify JSON `durableMilestone.timelineAdvisoryGaps` + evaluation instance rows; detail reader restores gaps.

## Delivered in slice 7

- Verify enricher evaluates **correlated finding instances** (targets + peer deployments) in one `durableMilestone` evaluation.

## Delivered in slice 8

- Verify enricher attaches **peer-instance runtime observations** from correlated finding instances that already completed verification (`TryAddPeerRuntimeObservation`).

## Next slices (ordered)

1. Broader inventory security properties beyond `allowBlobPublicAccess`.
2. Live rollout ingestion and recurrence-prevention binding.