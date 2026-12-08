# FND-191 — AI-06 agentic posture pack (engineering closeout — partial)

<<<<<<< HEAD
**Status:** Partial ship 2026-12-08 (v1.13). Full **33-rule** AI-06 corpus, embedded bundle curated JSON, coverage-proof integration for `agent-*` assignments; pre-finalize loads SecureNow operational findings, execute **GoldenManifest** (GPI) with curated **`evidenceHints`** fallback (including **`services[].Tags.agenticLexeme`**, **`services[].ServiceName.agenticLexeme`**, and **`relationships[].Description`**), Cognitive Services **content-safety inventory** (pinned Azure evidence package first, then newest project snapshot), **per-rule unproven summaries** on the policy-pack-coverage-proof checklist row, operator **pre-finalize UI bullets** for those summaries, **policy pack detail** proof-disposition table (`GET /v1/policy-packs/agentic-ai-06/proof-disposition`), **run-scoped live proof** on that surface when `?runId=` matches the scoped review (`AgenticAiMcpRunRuleProofQueryService` — same assigned-rule evaluation path as pre-finalize), **structured** `policyPackCoverageProof` on the pre-finalize checklist row (includes **`agenticPolicyPackId`** for direct pack-detail deep links; UI prefers JSON over parsing `Detail` text; **OpenAPI-typed** in `archlucid-ui`), truncated **`Detail` parity pointer** to `policyPackCoverageProof.unprovenAgentRules`, and pre-finalize navigation to the AI-06 **proof disposition** table (pack detail when pack id is known). Manifest contract includes **`RelationshipType.InvokesTool`** for GPI tool-surface proof. **v1.12** stacks on v1.11; **v1.13** adds tagged service and service-name lexeme GPI probes.
=======
**Status:** Partial ship 2026-12-08 (v1.14). Full **33-rule** AI-06 corpus, embedded bundle curated JSON, coverage-proof integration for `agent-*` assignments; pre-finalize loads SecureNow operational findings, execute **GoldenManifest** (GPI) with curated **`evidenceHints`** fallback (including **`services[].Tags.agenticLexeme`** and **`services[].ServiceName.agenticLexeme`**), Cognitive Services **content-safety inventory** (pinned Azure evidence package first, then newest project snapshot), **per-rule unproven summaries** on the policy-pack-coverage-proof checklist row, operator **pre-finalize UI bullets** for those summaries, **policy pack detail** proof-disposition table (`GET /v1/policy-packs/agentic-ai-06/proof-disposition`), **run-scoped live proof** on that surface when `?runId=` matches the scoped review (`AgenticAiMcpRunRuleProofQueryService` — same assigned-rule evaluation path as pre-finalize), **structured** `policyPackCoverageProof` on the pre-finalize checklist row (includes **`agenticPolicyPackId`** for direct pack-detail deep links), **GPI** `services[].Tags` and **`relationships[].Description`** evidenceHints paths, truncated **`Detail` parity pointer** to `policyPackCoverageProof.unprovenAgentRules`, and pre-finalize navigation to the AI-06 **proof disposition** table (pack detail when pack id is known). Manifest contract includes **`RelationshipType.InvokesTool`** for GPI tool-surface proof.
>>>>>>> f1f24911fe (FND-191 v1.14: adopt agenticLexeme hints in AI-06 corpus v1.1.1)

## Shipped

- **AI-06 samples:** `docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json` (**33** curated rules, `agent-*` prefix) and `docs/samples/policy-packs/agentic-ai-mcp.json` v1.1.1.
- **Tenant bundle:** `ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/agentic-ai-mcp.json` registered in `bundled-policy-packs-v1.manifest.json` (50 platform defaults).
- **Compliance catalog stubs:** `agent-registry-*` through `agent-blast-*` in `ga-starter-compliance.rules.json`.
- **SecureNow path proof (FND-191 seam):** `AgenticAiMcpSecureNowPathRuleProofEvaluator` — rules with `secureNowPathEvidence` pass only on cited `PathId` + operational finding metadata (`aiAgentExposure`, `aiRetrievalStoreWriteExposure`, `aiEgressExposure`, `aiDeclaredInfluenceExposure`). Content-safety-only configuration does not pass `agent-gate-003`.
- **Coverage proof:** `PolicyPackCoverageProofEvaluator` enforces assigned path-backed AI-06 rules via `PolicyPackCoverageProofOptions.SecureNowPathFindings` and manifest-only rules via `ExecuteGoldenManifest` + `AgenticAiMcpGoldenManifestRuleProofEvaluator`. `AgenticAiMcpPackCoverageProofOptionsBuilder` loads operational findings and execute manifest at pre-finalize when repositories are available.
- **Bundle:** `pack.curatedRules.v1` embedded in `Bundled/agentic-ai-mcp.json` for runtime catalog load.
- **Schema extension:** `secureNowPathEvidence` on curated rule entries (`CuratedRulesSecureNowPathEvidenceSection`).
- **Catalog:** `DefaultPolicyPackCatalog.AgenticAiMcpDisplayName` in cloud-neutral baseline set.

## Not done (leftovers)

<<<<<<< HEAD
- **GPI depth:** more curated rules adopting additional manifest hint paths beyond v1.13 lexeme probes.
- **Detail parity:** align truncated `Detail` text with full structured `unprovenAgentRules` for non-UI consumers (optional removal of the five-line `Detail` cap once JSON is canonical).
=======
- **GPI depth:** further hint paths or curated adoption beyond registry/blast rows updated in v1.1.1.
- **Detail parity:** optional removal of the five-line `Detail` cap now that structured JSON is canonical.
- **OpenAPI hygiene:** full Swagger snapshot regen when contract test host DI is green on trunk.
- **Closeout:** move partial → closed after owner sign-off.
>>>>>>> f1f24911fe (FND-191 v1.14: adopt agenticLexeme hints in AI-06 corpus v1.1.1)
- Live buyer dogfood narrative (GTM; not engineering closure).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AgenticAiMcp'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~MergedComplianceRulePackLoaderTests'
```