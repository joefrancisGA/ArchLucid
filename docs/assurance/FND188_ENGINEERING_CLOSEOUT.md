# FND-188 engineering closeout — retrieval-store write exposure

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## Shipped

- **Backing store:** `AiRetrievalStoreIndexBackingStoreCatalog` — storage counts as retrieval backing only when snapshot relationships link Search ↔ Storage (`DependsOn`, `ConnectsTo`, `RelatesTo`).
- **Matcher:** `AiRetrievalStoreWriteExposureMatcher` — Search `CanWrite`; Storage `CanWrite` only when linked backing store.
- **Insufficient evidence:** `AiRetrievalStoreSearchIndexAclEvidence` sets `aiRetrievalStoreIndexAclInsufficient` when index ACL/auth is absent; privilege severity follows insufficient-evidence band (no “integrity intact” copy).
- **Findings:** `AiRetrievalStoreWriteExposureNarrative` on AI-originating privilege paths via `AiAgentExposureFindingProjector` + `PrivilegePathEngine`.
- **Factory + inspect:** `aiRetrievalStoreWriteExposure` on ranked findings and path summaries; remediation factory view chips **Retrieval store write exposure** (`priorityView=retrieval-store-write-exposure` / `pathView=retrieval-store-write-exposure`); path inspect status tag (metadata).
- **Assurance:** FND-193 oracle cases for linked/unlinked backing storage and privilege-engine metadata tags; unit tests in `AiRetrievalStoreWriteExposureTests`.

## How reviewers inspect (buyer-safe)

| Surface | What to open |
| --- | --- |
| **Remediation factory** | Operator → Governance → Remediation factory → **Priority queue** or **Ranked paths** → view chip **Retrieval store write exposure**. Product line must be **security**. |
| **Path inspect** | Open a ranked path with a retrieval-write-tagged finding → **Retrieval store write exposure** status tag. |
| **Cited snapshot (offline)** | `dotnet test ArchLucid.Application.Tests --filter FullyQualifiedName~AiAgentExposureFnd193RegressionGateTests` |
| **Sample pack** | [`docs/demo/sample-pack/ai-retrieval-store-write-exposure-finding-example.json`](../demo/sample-pack/ai-retrieval-store-write-exposure-finding-example.json) |

## Scope note

Retrieval-write metadata is emitted on **AI-originating** privilege paths (same gate as FND-187 agent exposure). Write roles held by unrelated principals without an AI workload chain are out of scope for this closeout unless product reopens tagging policy.

## CI

- Same workflow as FND-187: `.github/workflows/fnd193-ai-agent-exposure-assurance.yml`
- Python mirror: `scripts/tests/test_fnd193_ai_agent_exposure_oracle.py`

## Explicitly next in the FND stream

| FND | Title |
| --- | --- |
| **FND-189** | Engineering complete — [`FND189_ENGINEERING_CLOSEOUT.md`](FND189_ENGINEERING_CLOSEOUT.md) |
| **FND-190** | Declared influence graph edges + authoring UX |
| **FND-191** | AI-06 posture pack rules citing paths |
| **FND-193** | Engineering complete — [`FND193_ENGINEERING_CLOSEOUT.md`](FND193_ENGINEERING_CLOSEOUT.md) |