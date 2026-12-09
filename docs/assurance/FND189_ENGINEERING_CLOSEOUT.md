# FND-189 engineering closeout — AI egress capability-to-flow

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## Shipped

- **Enumerator:** AI-originating privilege paths may terminate on inference, AI Search, Log Analytics, or Application Insights — not only classic data-bearing assets.
- **Tagging:** `aiEgressExposure` when the path is AI-bound and either hits an egress destination or cites unrestricted subnet egress (NSG allow). Private-only SQL/storage paths without those signals are **not** tagged as egress leaks.
- **Findings:** `AiEgressCapabilityToFlowNarrative` — honest **may reach** copy; explicitly not observed flow or flow-log proof.
- **Factory + inspect:** `aiEgressExposure` on ranked findings and path summaries; view chip `ai-egress-exposure`; path inspect status tag.
- **Assurance:** FND-193 oracle cases `ai-egress-capability-engine-positive` and `ai-egress-private-sql-negative`; `AiEgressCapabilityToFlowTests`.

## How reviewers inspect (buyer-safe)

| Surface | What to open |
| --- | --- |
| **Remediation factory** | View chip **AI egress exposure** (`priorityView=ai-egress-exposure` / `pathView=ai-egress-exposure`). |
| **Path inspect** | **AI egress exposure** tag on capability-to-flow findings. |
| **Offline** | `dotnet test --filter 'FullyQualifiedName~AiEgressCapabilityToFlowTests|AiAgentExposureFnd193RegressionGateTests'` |

## Deferred

- Explicit **public endpoint** property correlation beyond unrestricted egress + destination typing (follow-up if inventory ingest adds richer PaaS public-access edges).
- Dependency-only paths to logging/search without privilege read/write on that destination (needs graph seam if product requires).

## Next in FND stream

| FND | Title |
| --- | --- |
| **FND-190** | Declared influence graph edges + authoring UX |
| **FND-191** | AI-06 posture pack rules citing paths |