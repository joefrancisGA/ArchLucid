> **Scope:** Contributor-response plan for H2 rank **#93** — [SP 800-78-6 working draft: cryptographic algorithms and key sizes for PIV](https://csrc.nist.gov/pubs/sp/800/78/6/ipd) (NIST, 2026-06-12). **hosted platform** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-78-6 working draft: cryptographic algorithms and key sizes for PIV — response plan (rank #93)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-78-6-working-draft-cryptographic-algorithms-draft-pin.json`](nist-sp-800-78-6-working-draft-cryptographic-algorithms-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_78_6_WORKING_DRAFT_CRYPTOGRAPHIC_ALGORITHMS_DRAFT_PLATFORM_CROSSWALK.md`](NIST_SP_800_78_6_WORKING_DRAFT_CRYPTOGRAPHIC_ALGORITHMS_DRAFT_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#93** context for buyer conversations: Working draft for PIV cryptography. Relevant to federal identity reviews and to the token-size discussion in IR 8587.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_78_6_working_draft_cryptographic_algorithms_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
