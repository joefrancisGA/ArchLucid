# FND-191 engineering closeout — AI-06 agentic posture pack

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md). Merges: **#10277**–**#10284** (v1.12–v1.15).

## Shipped

- **AI-06 corpus v1.1.2:** `docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json` (**33** `agent-*` rules), bundled `agentic-ai-mcp.json` with embedded `pack.curatedRules.v1` (#50 platform defaults).
- **SecureNow path proof:** `AgenticAiMcpSecureNowPathRuleProofEvaluator` + `secureNowPathEvidence` on curated rules (`aiAgentExposure`, `aiRetrievalStoreWriteExposure`, `aiEgressExposure`, `aiDeclaredInfluenceExposure`; content-safety alone does not pass `agent-gate-003`).
- **GPI + coverage proof:** `PolicyPackCoverageProofEvaluator`, `AgenticAiMcpGoldenManifestRuleProofEvaluator`, `evidenceHints` (incl. `.agenticLexeme`, `relationships[].Description`), pre-finalize loaders via `AgenticAiMcpPackCoverageProofOptionsBuilder`.
- **Operator surfaces:** Structured `policyPackCoverageProof`, full `Detail`, pre-finalize bullets, `GET /v1/policy-packs/agentic-ai-06/proof-disposition`, run-scoped proof with `?runId=`, `agenticPolicyPackId` pack-detail deep link, UI typed via OpenAPI.
- **Manifest:** `RelationshipType.InvokesTool` for tool-surface GPI proof.
- **Assurance:** `FullyQualifiedName~AgenticAiMcp` unit tests; `scripts/tests/test_fnd191_engineering_closeout_smoke.py` in optional PR smoke.

## How reviewers inspect (buyer-safe)

| Surface | What to open |
| --- | --- |
| **Pre-finalize** | Review workspace → Pre-finalize checklist → policy pack coverage row → link to AI-06 proof disposition (pack detail when `agenticPolicyPackId` present). |
| **Pack detail** | Governance → Policy packs → Agentic AI & Tool-Use Governance → proof disposition table (optional `?runId=` for live assigned-rule proof). |
| **Offline** | `dotnet test ArchLucid.Application.Tests --filter FullyQualifiedName~AgenticAiMcp` |

**Not engineering closure:** Live buyer dogfood narrative and optional full OpenAPI snapshot regen when contract host allows — track separately (GTM / hygiene).

## Not done (out of engineering scope)

- Buyer dogfood on a live agent/MCP architecture review (GTM).
- Optional: further GPI hint paths or corpus tweaks only if product directs.
- Optional: full Swagger snapshot regen if drift appears outside targeted schema fields.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AgenticAiMcp'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~MergedComplianceRulePackLoaderTests'
python3 scripts/tests/test_fnd191_engineering_closeout_smoke.py
```