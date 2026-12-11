> **Scope:** Contributor-response plan for H2 rank **#97** — [SP 800-185 Rev. 1: SHA-3 derived functions (draft)](https://csrc.nist.gov/pubs/sp/800/185/r1/ipd) (NIST, 2026-10-08). **hosted platform** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-185 Rev. 1: SHA-3 derived functions (draft) — response plan (rank #97)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-185-rev1-sha-3-derived-functions-draft-draft-pin.json`](nist-sp-800-185-rev1-sha-3-derived-functions-draft-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_185_REV1_SHA_3_DERIVED_FUNCTIONS_DRAFT_DRAFT_PLATFORM_CROSSWALK.md`](NIST_SP_800_185_REV1_SHA_3_DERIVED_FUNCTIONS_DRAFT_DRAFT_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#97** context for buyer conversations: Draft update for cSHAKE, KMAC, TupleHash, and ParallelHash. Platform cryptography maintenance, with little architecture-review surface.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_185_rev1_sha_3_derived_functions_draft_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
