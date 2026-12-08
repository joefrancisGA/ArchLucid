# FND-191 — AI-06 agentic posture pack (engineering closeout — partial)

**Status:** Partial ship 2026-12-08 (v1.1). Full **33-rule** AI-06 corpus, embedded bundle curated JSON, coverage-proof integration for `agent-*` assignments; pre-finalize inherits stricter proof via empty path findings until operational loader is wired.

## Shipped

- **AI-06 samples:** `docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json` (**33** curated rules, `agent-*` prefix) and `docs/samples/policy-packs/agentic-ai-mcp.json` v1.1.0.
- **Tenant bundle:** `ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/agentic-ai-mcp.json` registered in `bundled-policy-packs-v1.manifest.json` (50 platform defaults).
- **Compliance catalog stubs:** `agent-registry-*` through `agent-blast-*` in `ga-starter-compliance.rules.json`.
- **SecureNow path proof (FND-191 seam):** `AgenticAiMcpSecureNowPathRuleProofEvaluator` — rules with `secureNowPathEvidence` pass only on cited `PathId` + operational finding metadata (`aiAgentExposure`, `aiRetrievalStoreWriteExposure`, `aiEgressExposure`, `aiDeclaredInfluenceExposure`). Content-safety-only configuration does not pass `agent-gate-003`.
- **Coverage proof:** `PolicyPackCoverageProofEvaluator` enforces assigned path-backed AI-06 rules via `PolicyPackCoverageProofOptions.SecureNowPathFindings` (bundled curated rules via `AgenticAiMcpBundledCuratedRulesCatalog`). `AgenticAiMcpOperationalFindingPathProofAdapter` adapts operational findings for callers.
- **Bundle:** `pack.curatedRules.v1` embedded in `Bundled/agentic-ai-mcp.json` for runtime catalog load.
- **Schema extension:** `secureNowPathEvidence` on curated rule entries (`CuratedRulesSecureNowPathEvidenceSection`).
- **Catalog:** `DefaultPolicyPackCatalog.AgenticAiMcpDisplayName` in cloud-neutral baseline set.

## Not done (leftovers)

- **Pre-finalize / execute:** load live operational findings into `PolicyPackCoverageProofOptions` (today pre-finalize passes empty path findings → agentic assignments with path rules correctly show as unproven advisory).
- **GPI manifest evaluator** for non-path `agent-*` rules (registry, auth, sandbox narrative rules).
- **SecureNow disposition** surfacing per-rule path proof status in operator UI.
- **DEFAULT_POLICY_PACKS_V1.md** table row for pack #50/51 (docs-only follow-up).
- Live buyer dogfood narrative (GTM; not engineering closure).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AgenticAiMcp'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~MergedComplianceRulePackLoaderTests'
```