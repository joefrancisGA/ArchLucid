> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#4** in the June–December 2026 publication review. It is not a CSA STAR submission, not an AI-CAIQ completion, and not proof of all 247 AICM control objectives.

# CSA AI Controls Matrix (AICM) v1.1 — response plan

**Status:** Thematic crosswalk documentation only; no AICM control-ID column in shipped packs.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 4, score 90.

**Publication:** [AI Controls Matrix v1.1 and AI-CAIQ](https://cloudsecurityalliance.org/artifacts/ai-controls-matrix-v1-1) (Cloud Security Alliance, 22 June 2026). CSA describes **247** control objectives across **18** security domains, with downloadable mappings to **ISO 42001**, **EU AI Act**, **NIST AI RMF**, **NIST AI 600-1**, ISO 27001, and BSI AIC4, plus role-specific implementation guides (Model Provider, Orchestrated Service Provider, Application Provider, AI Customer, Cloud Service Provider).

## Decision

ArchLucid **does not** ship the AICM spreadsheet, **does not** assert coverage of all 247 objectives, and **does not** submit to the CSA STAR registry on behalf of customers.

**Do** give procurement an honest **pack-level rollup** against the **same downstream frameworks** buyers see inside the CSA download, using architecture-review evidence from committed runs. Rollup: [`CSA_AICM_PACK_CROSSWALK_ROLLUP.md`](CSA_AICM_PACK_CROSSWALK_ROLLUP.md).

**Do** separate **host** posture (ArchLucid operator) from **customer** GenAI architecture (the sealed review package). Host CAIQ-style material stays in [`../security/CAIQ_LITE_2026.md`](../security/CAIQ_LITE_2026.md) and is **not** an AI-CAIQ substitute for the customer’s workload.

## Why this shape

Buyers asking for “AICM alignment” usually want one of three things: a **vendor questionnaire** (AI-CAIQ), a **control matrix** with IDs, or **evidence** that their Azure (or multi-cloud) AI design addresses governance themes CSA already mapped to ISO 42001 / EU AI Act / NIST AI RMF. ArchLucid already maps shipped packs to those frameworks **thematically**; duplicating CSA’s 247 rows inside the product without the official spreadsheet would be inaccurate and high-maintenance.

Authoring a dedicated `csa-aicm` pack is **deferred** until buyer signal exceeds maintaining the rollup and AI-02 (ISO 42001) content.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Vendor all 247 AICM objectives into policy-pack rules | Needs CSA spreadsheet as SoT and per-control evidence hints; out of scope for a six-month reaction slice |
| Claim “AICM v1.1 aligned” on marketing or trust center | CSA STAR / AI-CAIQ is an organizational attestation program, not a product label |
| Map SecureNow path rank to AICM | AICM is cloud-AI **system** controls; path rank is **inventory snapshot** architecture evidence (see BOD correspondence doc) |
| Replace CAIQ Lite with AI-CAIQ | Different questionnaires; CAIQ Lite remains host procurement support only |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Publish response plan + pack rollup; link from Pack A appendix and H2 ranking index | Rollup **Shipped** rows cite only slugs that exist in `bundled-policy-packs-v1.manifest.json` (Spec only rows stay placeholders) |
| 2 | Next content batch | Ship **AI-02** (`iso-42001-aims`) per spec | Pack rules cite ISO 42001 clauses; rollup row moves from “spec only” to “shipped” |
| 3 | Buyer-triggered | If RFPs name AICM IDs explicitly, add **read-only** crosswalk appendix with official CSA control IDs copied from the download — not paraphrased | Legal review of CSA terms; version pinned to AICM v1.1 |
| 4 | GTM | Procurement answer: “Architecture evidence mapped to themes CSA also maps to ISO 42001 / EU AI Act / NIST AI RMF; customer completes AI-CAIQ separately.” | No STAR / AICM certification wording in [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) violations |

## Buyer roles (CSA lens)

| CSA role guide | ArchLucid primary buyer |
| --- | --- |
| **Application Provider (AP)** | Teams shipping GenAI features — Pack A + agentic + (future) AI-01 / AI-03 packs on manifest evidence |
| **AI Customer (AIC)** | Enterprises consuming AOAI / Foundry / third-party AI — same packs on **their** architecture package |
| **Orchestrated Service Provider (OSP)** | Partial overlap with agentic pack + Azure PaaS / data-layer packs when the manifest shows platform orchestration |
| **CSP / Model Provider (MP)** | Host posture via trust pack and CAIQ Lite only — **not** conflated with customer workload review |

## Security, scalability, reliability, and cost

**Security:** The rollup avoids implying runtime control satisfaction; packs remain architecture-review posture questions.

**Scalability:** Pack-level rollup avoids a 247-row sync job on every CSA edit.

**Reliability:** Committed manifest remains unit of truth; CSA crosswalk is explanatory metadata, not a scoring input.

**Cost:** Documentation-only slice; STAR submission and third-party AI-CAIQ audits remain customer/GTM owner cost.

## Verification

- Pack slugs in the rollup are checked by [`../../scripts/ci/tests/test_csa_aicm_pack_crosswalk.py`](../../scripts/ci/tests/test_csa_aicm_pack_crosswalk.py).
- Shipped AI governance pack text does not claim AICM or STAR certification (same test).