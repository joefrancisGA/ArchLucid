# FND-191 — AI-06 agentic posture pack (engineering closeout — partial)

**Status:** Partial ship 2026-12-08. Path-proof evaluator and initial AI-06 curated corpus; not full ~33-rule corpus or GPI execute integration.

## Shipped

- **AI-06 samples:** `docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json` (19 curated rules, `agent-*` prefix) and `docs/samples/policy-packs/agentic-ai-mcp.json`.
- **Tenant bundle:** `ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/agentic-ai-mcp.json` registered in `bundled-policy-packs-v1.manifest.json` (50 platform defaults).
- **Compliance catalog stubs:** `agent-registry-*` through `agent-blast-*` in `ga-starter-compliance.rules.json`.
- **SecureNow path proof (FND-191 seam):** `AgenticAiMcpSecureNowPathRuleProofEvaluator` — rules with `secureNowPathEvidence` pass only on cited `PathId` + operational finding metadata (`aiAgentExposure`, `aiRetrievalStoreWriteExposure`, `aiEgressExposure`, `aiDeclaredInfluenceExposure`). Content-safety-only configuration does not pass `agent-gate-003`.
- **Schema extension:** `secureNowPathEvidence` on curated rule entries (`CuratedRulesSecureNowPathEvidenceSection`).
- **Catalog:** `DefaultPolicyPackCatalog.AgenticAiMcpDisplayName` in cloud-neutral baseline set.

## Not done (leftovers)

- Expand curated corpus toward **~33 rules** per `SPEC_AI06_AGENTIC_AI.md` (remaining `agent-*` sub-corpus depth).
- Wire path-proof evaluator into **execute / pre-finalize / SecureNow disposition** flows (today: library + unit tests only).
- **GPI manifest evaluator** for non-path `agent-*` rules (registry, auth, sandbox narrative rules).
- **UI:** assign AI-06 pack visibility in operator templates parity with AI Governance pack.
- **DEFAULT_POLICY_PACKS_V1.md** table row for pack #51 (docs-only follow-up).
- Live buyer dogfood narrative (GTM; not engineering closure).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AgenticAiMcp'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~MergedComplianceRulePackLoaderTests'
```