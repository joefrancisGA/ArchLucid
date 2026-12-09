# FND-185 / FND-186 engineering closeout — AI workload classification and identity binding

**Status:** Engineering complete (2026-12-08). Optional polish merged 2026-12-08 ([#10328](https://github.com/joefrancisGA/ArchLucid/pull/10328), [#10344](https://github.com/joefrancisGA/ArchLucid/pull/10344)). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## FND-185 — Shipped

- `AzureAiWorkloadClassifier` + wire names ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)).
- Operator UI: resource explorer and hub **AI workload** tags; list API **`aiWorkloadKind`** on `CloudResourceSummary`.
- Data-flow parity: classified types (including ML workspaces) resolve a stage in `AzureInventoryDataFlowStageResolver` (Transform).
- Optional: persisted **`AiWorkloadKind`** on `CloudResourceIdentities` (migration **458**; materialize upsert; explorer prefers stored kind with `resourceType` fallback) ([#10328](https://github.com/joefrancisGA/ArchLucid/pull/10328)).

## FND-186 — Shipped

- `AzureAiWorkloadIdentityBinder` in analysis ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)).
- Hub **`aiWorkloadExposure`** (per-resource snapshot binding).
- **`GET /v1/infra-evidence/snapshots/{snapshotId}/ai-workload-identity-bindings`** list API.
- Resource hub **AI workloads on this snapshot** panel (bindings table, highlights current ARM id).
- Optional: materialized binding rows per snapshot (migration **459**); fail-soft **Entra** direct-group node ids on API and hub; **`EntraDirectGroupNodeIdsJson`** on materialized rows (migration **460**) ([#10344](https://github.com/joefrancisGA/ArchLucid/pull/10344)).

## How reviewers inspect

| Surface | What to open |
| --- | --- |
| **Resource explorer** | Governance → Infrastructure → Resources → AI workload tag on classified rows. |
| **Resource hub** | Open an AI workload → **AI workload exposure** strip + snapshot bindings table when a snapshot is in scope. |
| **API** | `GET …/cloud-resources` (`aiWorkloadKind`); `GET …/ai-workload-identity-bindings`. |

## Optional polish

All items tracked in [`FND185_FND186_AI_EXPOSURE_REMAINDER.md`](FND185_FND186_AI_EXPOSURE_REMAINDER.md) are **shipped** (migrations **458**–**460**). No open engineering work remains on FND-185 or FND-186.

## Remainder tracking

Historical checklist: [`FND185_FND186_AI_EXPOSURE_REMAINDER.md`](FND185_FND186_AI_EXPOSURE_REMAINDER.md).

## CI / smoke

- `scripts/tests/test_fnd185_fnd186_ai_exposure_remainder_smoke.py`
- `scripts/tests/test_fnd185_fnd186_engineering_closeout_smoke.py`