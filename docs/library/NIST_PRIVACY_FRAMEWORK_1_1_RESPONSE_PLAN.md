> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#16** in the June–December 2026 publication review. It is not a NIST Privacy Framework conformity assessment, not a privacy program certification, and not proof of coverage for every PF 1.1 Core subcategory.

# NIST Privacy Framework 1.1 — response plan

**Status:** Thematic crosswalk and corpus-drift documentation only; no PF 1.1 Core row import in shipped pack rules in this slice.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 16, score 81.

**Publication:** [NIST Privacy Framework 1.1 Core](https://www.nist.gov/system/files/documents/2026/12/08/NIST%20Privacy%20Framework%201.1%20Core.pdf) (NIST CSWP 40, 8 December 2026). NIST realigns privacy outcomes with **CSF 2.0** and reorganizes identity-related subcategories relative to Privacy Framework 1.0.

**Index:** [`nist-privacy-framework-1-1-pin.json`](nist-privacy-framework-1-1-pin.json) · **Crosswalk:** [`NIST_PRIVACY_FRAMEWORK_1_1_PACK_CROSSWALK.md`](NIST_PRIVACY_FRAMEWORK_1_1_PACK_CROSSWALK.md)

## Decision

ArchLucid **does not** certify customer privacy programs against PF 1.1, assert **full Core coverage**, or treat architecture reviews as completion of a customer privacy program.

**Do** document **where** existing packs and sample corpora still cite **Privacy Framework 1.0-era** subcategory vocabulary (especially ARC-AMPE `arc-ampe-pf-*` samples) and how bundled **CSF 2.0** themes relate to PF 1.1 directionally.

**Do** separate **host** operator posture from **customer** workload privacy programs (same pattern as CSA AICM rank #4).

**Do not** rename pack rule IDs or renumber bundled manifests in this documentation slice.

## Why this shape

Federal and healthcare buyers already see **NIST CSF 2.0** on the committed manifest (`nist-csf-2-architecture`). PF 1.1 is the privacy complement buyers may ask about in the same procurement thread. Re-importing the entire PF 1.1 Core into policy-pack JSON without NIST’s official mapping tables would be high-maintenance and easy to misstate.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Bulk-rewrite all `arc-ampe-pf-*` sample rules to PF 1.1 IDs immediately | Needs owner-approved ARC-AMPE corpus refresh and legal review of ACA AE citations |
| Market PF 1.1 alignment claims on trust surfaces | Organizational privacy program attestation, not a product label |
| Merge PF into SecureNow path rank | PF is program and processing governance; path rank stays inventory snapshot evidence |
| Replace `gdpr-baseline` with a PF-only pack | GDPR legal questions and PF outcome taxonomy serve different procurement paths |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Publish response plan, pin, and pack crosswalk; link from H2 index | Crosswalk lists bundled vs sample corpora with honest PF version drift |
| 2 | Content batch | Refresh ARC-AMPE PF sample rules when ACA AE tables pin PF 1.1 rows | Owner signs pack version bump |
| 3 | Buyer-triggered | If RFPs require PF 1.1 Core IDs, add read-only appendix with official NIST rows copied from CSWP 40 — not paraphrased | Version pinned to PF 1.1 |
| 4 | GTM | Procurement answer: “Architecture evidence cites CSF and privacy **themes** on your manifest; your privacy office owns PF 1.1 program mapping.” | No PF certification wording in [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) violations |

## Security, scalability, reliability, and cost

**Security:** Avoid implying runtime privacy control satisfaction from static architecture posture questions.

**Scalability:** Document drift instead of silent auto-renaming hundreds of sample rule citations.

**Reliability:** Bundled manifest remains unit of truth; PF crosswalk is explanatory metadata.

**Cost:** Documentation-only slice; customer privacy assessments remain owner or customer cost.

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_privacy_framework_1_1_honesty`
- `python3 scripts/ci/check_doc_links.py`