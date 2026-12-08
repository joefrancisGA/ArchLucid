# FND-185 / FND-186 engineering closeout — AI workload classification and identity binding

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## FND-185 — Shipped

- `AzureAiWorkloadClassifier` + wire names ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)).
- Operator UI: resource explorer and hub **AI workload** tags; list API **`aiWorkloadKind`** on `CloudResourceSummary`.
- Data-flow parity: classified types (including ML workspaces) resolve a stage in `AzureInventoryDataFlowStageResolver` (Transform).

## FND-186 — Shipped

- `AzureAiWorkloadIdentityBinder` in analysis ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)).
- Hub **`aiWorkloadExposure`** (per-resource snapshot binding).
- **`GET /v1/infra-evidence/snapshots/{snapshotId}/ai-workload-identity-bindings`** list API.
- Resource hub **AI workloads on this snapshot** panel (bindings table, highlights current ARM id).

## How reviewers inspect

| Surface | What to open |
| --- | --- |
| **Resource explorer** | Governance → Infrastructure → Resources → AI workload tag on classified rows. |
| **Resource hub** | Open an AI workload → **AI workload exposure** strip + snapshot bindings table when a snapshot is in scope. |
| **API** | `GET …/cloud-resources` (`aiWorkloadKind`); `GET …/ai-workload-identity-bindings`. |

## Explicitly deferred (not engineering blockers)

| Item | Rationale |
| --- | --- |
| SQL `AiWorkloadKind` on `CloudResourceIdentities` | Optional polish; list API classifies at read time. |
| Materialized binding table at ingest | List API and engines read snapshot relationships; no product contract requires SQL persistence today. |
| Entra companion expansion | Plan requires fail-soft companions; no Graph calls in this FND stream. |

## Remainder tracking

Optional follow-ups only: [`FND185_FND186_AI_EXPOSURE_REMAINDER.md`](FND185_FND186_AI_EXPOSURE_REMAINDER.md).

## CI / smoke

- `scripts/tests/test_fnd185_fnd186_ai_exposure_remainder_smoke.py`
- `scripts/tests/test_fnd185_fnd186_engineering_closeout_smoke.py`