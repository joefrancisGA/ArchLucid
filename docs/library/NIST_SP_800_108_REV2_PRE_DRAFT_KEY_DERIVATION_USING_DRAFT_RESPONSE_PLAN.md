> **Scope:** Contributor-response plan for H2 rank **#96** — [SP 800-108 Rev. 2 pre-draft: key derivation using pseudorandom functions](https://csrc.nist.gov/pubs/sp/800/108/r2/ipd) (NIST, 2026-11-04). **hosted platform** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-108 Rev. 2 pre-draft: key derivation using pseudorandom functions — response plan (rank #96)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-108-rev2-pre-draft-key-derivation-using-draft-pin.json`](nist-sp-800-108-rev2-pre-draft-key-derivation-using-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_108_REV2_PRE_DRAFT_KEY_DERIVATION_USING_DRAFT_PLATFORM_CROSSWALK.md`](NIST_SP_800_108_REV2_PRE_DRAFT_KEY_DERIVATION_USING_DRAFT_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#96** context for buyer conversations: Pre-draft key-derivation update. Platform cryptography maintenance, with little buyer visibility until it finalizes.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_108_rev2_pre_draft_key_derivation_using_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
