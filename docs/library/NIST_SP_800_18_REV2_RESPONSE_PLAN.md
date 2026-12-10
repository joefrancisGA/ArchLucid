> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#18** in the June–December 2026 publication review. It is not NIST authorization guidance, not SSP authoring as a service, and not proof that a sealed review package equals a system security plan.

# NIST SP 800-18 Rev. 2 — response plan

**Status:** Procurement and honesty documentation only; no OSCAL SSP generator in this slice.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 18, score 80.

**Publication:** [SP 800-18 Rev. 2: Guide for Developing Security and Privacy Plans for Federal Information Systems](https://csrc.nist.gov/pubs/sp/800/18/r2/final) (NIST, 30 June 2026). Final revision aligns system plan content with the Risk Management Framework and machine-readable reporting expectations.

**Index:** [`nist-sp-800-18-rev2-pin.json`](nist-sp-800-18-rev2-pin.json) · **Crosswalk:** [`NIST_SP_800_18_REV2_REVIEW_PACKAGE_CROSSWALK.md`](NIST_SP_800_18_REV2_REVIEW_PACKAGE_CROSSWALK.md)

**Related:** sealed record — [`customer-facing/REVIEW_RECORD_INTEGRITY.md`](customer-facing/REVIEW_RECORD_INTEGRITY.md) · finalize vs async — [`TRANSACTIONAL_FINALIZE_VS_OUTBOX_CONTRACT.md`](TRANSACTIONAL_FINALIZE_VS_OUTBOX_CONTRACT.md)

## Decision

ArchLucid **does not** generate customer **system security plans**, **privacy plans**, or **supply-chain plan** volumes from Rev. 2 templates, and **does not** imply **authorization to operate** from a finalized architecture review.

**Do** describe the **sealed review package** (committed golden manifest + integrity narrative) as **structured evidence** federal buyers may attach while their team maintains the official SP 800-18 plan in their GRC toolchain.

**Do** keep ARC-AMPE sample disclaimers (“not SSPP authoring”) distinct from federal SP 800-18 buyer language — see crosswalk.

## Why this shape

Rev. 2 is close to how ArchLucid already talks about **committed packages**, but the **plan owner** remains the customer agency. Automating SSP chapters without assessor scope would over-claim and collide with TB-1003/TB-1004 honesty matrices.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| OSCAL SSP export from golden manifest | Needs authorized template mapping and assessor validation — deferred |
| Market Rev. 2 conformity labels on the product | Plan conformance is organizational, not a SaaS label |
| Merge with SI RMF 2.0 draft response | Rank #1 SI RMF stays draft-pinned; 800-18 is final Rev. 2 system-plan guide |
| Replace supply-chain pack with 800-18 appendix | Shipped `supply-chain-sbom` already thematic |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Pin, plan, crosswalk, H2 link, honesty test | CI unittest green |
| 2 | Buyer-triggered | If RFPs require OSCAL, open ADR for export scope | Owner authorized |
| 3 | GTM | Procurement script uses crosswalk suggested sentence | No SSP/ATO overclaims in claim boundary |
| 4 | Content | ARC-AMPE Volume II pointers stay advisory P2 | No accidental “SSPP = 800-18” equivalence |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_18_rev2_honesty`
- `python3 scripts/ci/check_doc_links.py`