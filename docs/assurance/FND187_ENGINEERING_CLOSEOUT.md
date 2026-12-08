# FND-187 engineering closeout — agent blast radius

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## Shipped

- **FND-186 bindings in analysis:** `AzureAiWorkloadIdentityBinder` + neighborhood seeds (`AiAgentExposureNeighborhoodSeedAugmenter`) so privilege, reachability, toxic, and capability-to-flow runs always consider AI workload ↔ identity bindings on incremental recompute.
- **Findings:** `AiAgentExposureFindingProjector` on privilege, intended-reachability, and capability-to-flow paths (`aiAgentExposure` metadata, cited `PathId`).
- **Factory + inspect UI:** Remediation factory `priorityView` / `pathView` `ai-agent-exposure`; path inspect status tags.
- **Neighborhood:** Capability-to-flow honors `SecureNowArchitectEngineRunScope` in `SecureNowArchitectNeighborhoodRunner`.
- **Assurance:** Pinned synthetic snapshot `a1870000-0000-4000-8000-000000000187` and JSON oracle `tests/assurance/fnd193/ai-agent-exposure-regression-cases.json` via `AiAgentExposureFnd193RegressionGateTests` (ranker-independent).

## How reviewers inspect (buyer-safe)

| Surface | What to open |
| --- | --- |
| **Remediation factory** | Operator → Governance → Remediation factory → **Priority queue** or **Ranked paths** → view chip **AI agent exposure** (`priorityView=ai-agent-exposure` / `pathView=ai-agent-exposure`). Product line must be **security**. |
| **Path inspect** | Open a ranked path with an AI-tagged finding → **AI agent exposure** status tag on the finding row. |
| **Cited snapshot (offline)** | Run `dotnet test ArchLucid.Application.Tests --filter FullyQualifiedName~AiAgentExposureFnd193RegressionGateTests` — materializes findings with `PathId` on the pinned synthetic inventory. |
| **Sample pack (slides/docs)** | [`docs/demo/sample-pack/ai-agent-exposure-finding-example.json`](../demo/sample-pack/ai-agent-exposure-finding-example.json) |

**Not required for engineering close:** Live Contoso / product-tour demo workspaces still use architecture-run findings, not Azure inventory SecureNow rows. A SQL-seeded Azure inventory demo with visible AI exposure rows is a **follow-on demo/GTM** slice, not a blocker for FND-187 code.

## CI

- Workflow: `.github/workflows/fnd193-ai-agent-exposure-assurance.yml`
- Python mirror: `scripts/tests/test_fnd193_ai_agent_exposure_oracle.py`

## Explicitly next in the FND stream

| FND | Title |
| --- | --- |
| **FND-188** | Engineering complete — [`FND188_ENGINEERING_CLOSEOUT.md`](FND188_ENGINEERING_CLOSEOUT.md) |
| **FND-189** | AI egress capability-to-flow policy from bound identities |
| **FND-190** | Declared influence graph edges + authoring UX |
| **FND-191** | AI-06 posture pack rules citing paths |
| **FND-193 (remainder)** | Egress edge matrix, influence current vs expired in graph (beyond catalog unit slice) |