# FND-191 — AI-06 agentic posture pack (engineering closeout — partial)

**Status:** Partial ship 2026-12-08 (v1.4). Full **33-rule** AI-06 corpus, embedded bundle curated JSON, coverage-proof integration for `agent-*` assignments; pre-finalize loads SecureNow operational findings, execute **GoldenManifest** (GPI), and Cognitive Services **content-safety inventory** when `agent-gate-003` (or other `configurationEvidenceAloneInsufficient` path rules) is assigned.

## Shipped

- **AI-06 samples:** `docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json` (**33** curated rules, `agent-*` prefix) and `docs/samples/policy-packs/agentic-ai-mcp.json` v1.1.0.
- **Tenant bundle:** `ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/agentic-ai-mcp.json` registered in `bundled-policy-packs-v1.manifest.json` (50 platform defaults).
- **Compliance catalog stubs:** `agent-registry-*` through `agent-blast-*` in `ga-starter-compliance.rules.json`.
- **SecureNow path proof (FND-191 seam):** `AgenticAiMcpSecureNowPathRuleProofEvaluator` — rules with `secureNowPathEvidence` pass only on cited `PathId` + operational finding metadata (`aiAgentExposure`, `aiRetrievalStoreWriteExposure`, `aiEgressExposure`, `aiDeclaredInfluenceExposure`). Content-safety-only configuration does not pass `agent-gate-003`.
- **Coverage proof:** `PolicyPackCoverageProofEvaluator` enforces assigned path-backed AI-06 rules via `PolicyPackCoverageProofOptions.SecureNowPathFindings` and manifest-only rules via `ExecuteGoldenManifest` + `AgenticAiMcpGoldenManifestRuleProofEvaluator`. `AgenticAiMcpPackCoverageProofOptionsBuilder` loads operational findings and execute manifest at pre-finalize when repositories are available.
- **Bundle:** `pack.curatedRules.v1` embedded in `Bundled/agentic-ai-mcp.json` for runtime catalog load.
- **Schema extension:** `secureNowPathEvidence` on curated rule entries (`CuratedRulesSecureNowPathEvidenceSection`).
- **Catalog:** `DefaultPolicyPackCatalog.AgenticAiMcpDisplayName` in cloud-neutral baseline set.

## Not done (leftovers)

- **Inventory snapshot binding:** content-safety probe uses the newest succeeded Azure inventory snapshot in project scope, not necessarily the run's execute snapshot id.
- **GPI heuristic depth:** corpus-level manifest keyword proof is shipped; per-rule `evidenceHints` parsing and formal `InvokesTool` relationship type remain follow-up.
- **SecureNow disposition** surfacing per-rule path proof status in operator UI.
- Live buyer dogfood narrative (GTM; not engineering closure).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AgenticAiMcp'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~MergedComplianceRulePackLoaderTests'
```