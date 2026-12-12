> **Scope:** Contributor-response plan for H2 rank **#92** — [SP 800-38D Rev. 1 second pre-draft: GCM and GMAC](https://csrc.nist.gov/pubs/sp/800/38/d/r1/ipd) (NIST, 2026-06-01). **hosted platform** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-38D Rev. 1 second pre-draft: GCM and GMAC — response plan (rank #92)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-38-rev1-38d-second-pre-draft-gcm-draft-pin.json`](nist-sp-800-38-rev1-38d-second-pre-draft-gcm-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_38_REV1_38D_SECOND_PRE_DRAFT_GCM_DRAFT_PLATFORM_CROSSWALK.md`](NIST_SP_800_38_REV1_38D_SECOND_PRE_DRAFT_GCM_DRAFT_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#92** context for buyer conversations: Second pre-draft on GCM, dated 1 Jun, at the edge of the window. TLS and storage modes in the hosted platform depend on this mode.

**Do** keep sealed review and path-ranking honesty: cited evidence on committed packages — not live telemetry, not attestation.

**Do not** imply certification, regulatory endorsement, or automated enforcement of this publication in-product.

## Do not (buyer copy)

- **Do not** claim **compliant**, **certified**, **endorsed**, or **validated** by the publisher for exports or marketing.
- **Do not** merge this publication with unrelated slices into a single attestation sentence.
- **Do not** replace customer-owned programs (risk, crypto, OT, or operations) with architecture-review manifests alone.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Interpretation and risk acceptance | Customer | Crosswalk + honesty unittest |
| Evidence in review or paths | Product | Intake and compare UX |
| Final publication tracking | GTM | Re-pin when sources finalize |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_38_rev1_38d_second_pre_draft_gcm_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
