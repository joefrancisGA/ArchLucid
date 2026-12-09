> **Scope:** Contributor-reference rollup for procurement and solutions engineers. Maps **shipped** ArchLucid policy packs to the **frameworks CSA publishes inside AICM v1.1** — not to individual AICM control objective IDs. Not a conformity assessment.

# CSA AICM v1.1 — ArchLucid pack rollup (framework overlap)

**Use with:** [`CSA_AICM_V1_1_RESPONSE_PLAN.md`](CSA_AICM_V1_1_RESPONSE_PLAN.md) · CSA download [AICM v1.1](https://cloudsecurityalliance.org/artifacts/ai-controls-matrix-v1-1) · Pack catalog [`../go-to-market/DEFAULT_POLICY_PACKS_V1.md`](../go-to-market/DEFAULT_POLICY_PACKS_V1.md)

CSA’s spreadsheet lists **247** objectives across **18** domains. This table does **not** reproduce those domains or IDs. It answers: *which ArchLucid packs give architecture-review evidence on the same normative themes CSA maps to ISO 42001, the EU AI Act, and NIST AI RMF?*

**Status column:** **Shipped** rows must resolve to a slug in `bundled-policy-packs-v1.manifest.json`. **Spec only** rows name planned slugs from design specs — they are not bundled until the pack ships.

| Pack | Pack slug | Status | What the committed manifest can evidence | CSA-published framework overlap (via AICM download, not ArchLucid certification) | Honest gap |
| --- | --- | --- | --- | --- | --- |
| AI Governance / Responsible AI | `ai-governance-responsible-ai` | **Shipped** | Model inventory, oversight, logging themes, EU Annex III motifs | NIST AI RMF v1.0 themes; EU AI Act thematic strings in `frameworkMappings` | No per-AICM objective ID; not ISO 42001 clause coverage |
| Agentic AI & Tool-Use Governance | `agentic-ai-mcp` | **Shipped** | Tool audit, least privilege, MCP/agent boundaries | OWASP LLM v1.1 cross-refs; overlaps AICM LLM lifecycle / threat pillars at **theme** level only | Not OWASP 2026 pack; not runtime agency proof |
| Security architecture baseline | `security-architecture-baseline` | **Shipped** | CIS Azure / OWASP ASVS **themes** on cloud workload | ISO 27001 / CCM-adjacent infrastructure controls in CSA stack | Not CCM or AICM infrastructure matrix |
| NIST CSF 2 architecture | `nist-csf-2-architecture` | **Shipped** | CSF outcome themes on architecture | NIST ecosystem alignment AICM cites | Not CSF tier certification |
| Azure OpenAI / PaaS / data-layer (Azure-focused buyers) | `azure-paas-security`, `azure-data-layer-security`, `azure-waf` | **Shipped** | Azure AI-adjacent service posture on manifest | CSP / OSP role guides in CSA artifact (customer must map role) | Not Microsoft WAF certification |
| Supply chain / SBOM | `supply-chain-sbom` | **Shipped** | SBOM and dependency themes | AICM supply-chain pillar themes | Not full SSDF or CSA SBOM attestation |
| ISO/IEC 42001 AIMS | `iso-42001-aims` | **Spec only** ([`ai-pack-design-specs/SPEC_AI02_ISO_42001.md`](ai-pack-design-specs/SPEC_AI02_ISO_42001.md)) | — | Primary ISO 42001 mapping buyers expect next to AICM | Pack not authored |
| OWASP LLM Top 10 | `owasp-llm-top10` | **Spec only** ([`ai-pack-design-specs/SPEC_AI01_OWASP_LLM_TOP10.md`](ai-pack-design-specs/SPEC_AI01_OWASP_LLM_TOP10.md)) | — | Threat categories in AICM spreadsheet | Pack not authored (2026 edition targeted in spec) |
| Azure OpenAI / AI Foundry | `azure-openai-foundry` | **Spec only** ([`ai-pack-design-specs/SPEC_AI03_AZURE_OPENAI_FOUNDRY.md`](ai-pack-design-specs/SPEC_AI03_AZURE_OPENAI_FOUNDRY.md)) | — | OSP/AP implementation guides | Pack not authored |

Platform (host) vs workload:

| Surface | Artifact | Relation to AICM |
| --- | --- | --- |
| ArchLucid **operator** | [`../security/CAIQ_LITE_2026.md`](../security/CAIQ_LITE_2026.md) | CAIQ **Lite** pre-fill for host questions — map rows to CSA CAIQ v4 download for STAR; **not** AI-CAIQ |
| Customer **GenAI architecture** | Committed review package + assigned packs above | Evidence input for customer’s AI-CAIQ / internal control matrix |

## Suggested procurement answer

“ArchLucid produces **architecture-review evidence** against our bundled AI governance, agentic, and cloud baseline packs. Those packs map **thematically** to NIST AI RMF, EU AI Act motifs, and ISO 27001-style controls — the same normative sets CSA documents inside **AICM v1.1**. We do **not** complete the **AI-CAIQ** or STAR Level 1 submission for your workload. You use your committed package as **evidence attachments** while your team fills CSA’s questionnaire from the official download.”

## Maintenance

When CSA releases AICM v1.2+, update this rollup’s version pin and re-check bundled slugs against [`../../ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json`](../../ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json). Do not add AICM objective IDs without the spreadsheet column in-repo under `docs/samples/` or CSA-approved excerpt.