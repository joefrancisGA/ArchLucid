> **Scope:** Contributor-reference crosswalk for procurement and content owners. Maps **existing** ArchLucid pack and sample corpora to **Privacy Framework 1.1** direction — not PF 1.1 Core row coverage and not a conformity assessment.

# NIST Privacy Framework 1.1 — pack and corpus crosswalk

**Use with:** [`NIST_PRIVACY_FRAMEWORK_1_1_RESPONSE_PLAN.md`](NIST_PRIVACY_FRAMEWORK_1_1_RESPONSE_PLAN.md) · **Pin:** [`nist-privacy-framework-1-1-pin.json`](nist-privacy-framework-1-1-pin.json) · NIST [Privacy Framework 1.1 Core PDF](https://www.nist.gov/system/files/documents/2026/12/08/NIST%20Privacy%20Framework%201.1%20Core.pdf)

PF 1.1 reorganizes privacy outcomes alongside **NIST CSF 2.0** and updates identity-related subcategories versus Privacy Framework 1.0. This table answers: *where does ArchLucid already cite privacy or CSF themes, and what version drift should buyers expect?*

## Bundled policy packs (committed manifest)

| Pack slug | Status | Privacy / CSF posture | PF 1.1 honest limit |
| --- | --- | --- | --- |
| `nist-csf-2-architecture` | **Shipped** | CSF 2.0 Govern / Identify / Protect / Detect / Respond / Recover **themes** on architecture evidence | Complements PF 1.1 direction; does **not** ship PF 1.1 Core subcategory IDs |
| `gdpr-baseline` | **Shipped** | GDPR-style privacy and data-protection **themes** (encryption, minimization, region constraints) | Legal GDPR program is customer-owned; not a PF Core substitute |
| `ai-governance-responsible-ai` | **Shipped** | NIST AI RMF v1.0 and EU AI Act motifs on model inventory and oversight | AI governance pack ≠ full privacy program |
| `security-architecture-baseline` | **Shipped** | CIS / OWASP ASVS infrastructure themes | Infrastructure baseline ≠ PF processing inventory |

Manifest source of truth: [`../../ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json`](../../ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json).

## Sample and authoring corpora (not bundled unless listed above)

| Corpus | PF vocabulary cited | Where | Drift note (PF 1.1) |
| --- | --- | --- | --- |
| `arc-ampe-pf-*` sample rules | Identify-P, Govern-P, Control-P, Communicate-P, Protect-P subcategory IDs (ACA AE / ARC-AMPE tables) | [`docs/samples/policy-packs/arc-ampe-architecture-themes-rules-v1.json`](../samples/policy-packs/arc-ampe-architecture-themes-rules-v1.json) · [`POLICY_PACK_ARC_AMPE_DESIGN.md`](POLICY_PACK_ARC_AMPE_DESIGN.md) | Authored against **Privacy Framework 1.0-era** ACA AE profile tables; subcategory moves in PF 1.1 require owner refresh before claiming PF 1.1 ID parity |
| Snowflake security sample pack | Thematic “NIST Privacy Framework” string on select rules | [`docs/samples/policy-packs/snowflake-security-rules-v1.json`](../samples/policy-packs/snowflake-security-rules-v1.json) | Theme label only — no PF 1.1 Core row import |
| ARC-AMPE authoring prompts | `arc-ampe-pf-` pack context | [`authoring-prompts/PACK_CONTEXTS.md`](authoring-prompts/PACK_CONTEXTS.md) | Prompt corpus unchanged until PF 1.1 table sync |

## Suggested procurement answer

“ArchLucid’s **committed manifest** gives architecture-review evidence on **CSF 2.0** and privacy **themes** (including GDPR-oriented baseline questions where assigned). NIST **Privacy Framework 1.1** is the privacy complement your program office maps to processing activities and accountability measures. We do **not** certify your PF 1.1 program or reproduce every Core subcategory inside the product. Your sealed package is **evidence input** while your privacy team maintains the official PF mapping from NIST CSWP 40.”

## Maintenance

When NIST publishes PF 1.2+ or ACA AE updates PF tables, refresh this crosswalk’s version pin and re-run `scripts/ci/tests/test_nist_privacy_framework_1_1_honesty.py`. Do not add PF Core IDs without an official excerpt path under `docs/samples/` or NIST-approved copy.