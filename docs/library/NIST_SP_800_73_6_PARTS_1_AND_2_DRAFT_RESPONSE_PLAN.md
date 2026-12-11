> **Scope:** Contributor-response plan for H2 rank **#99** — [SP 800-73-6 Parts 1 and 2 working drafts: PIV data model and card commands](https://csrc.nist.gov/pubs/sp/800/73/6/pt1/ipd) (NIST, 2026-06-12). **hosted platform** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-73-6 Parts 1 and 2 working drafts: PIV data model and card commands — response plan (rank #99)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-73-6-parts-1-and-2-draft-pin.json`](nist-sp-800-73-6-parts-1-and-2-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_73_6_PARTS_1_AND_2_DRAFT_PLATFORM_CROSSWALK.md`](NIST_SP_800_73_6_PARTS_1_AND_2_DRAFT_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#99** context for buyer conversations: Working drafts of the PIV data model and card command interface, published together on 12 Jun. Federal credentialing detail. Narrow product effect.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_73_6_parts_1_and_2_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
