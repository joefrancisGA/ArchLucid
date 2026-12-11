> **Scope:** Contributor-response plan for H2 rank **#51** — [SP 800-126 Rev. 4: SCAP 1.4](https://csrc.nist.gov/pubs/sp/800/126/r4/final) (NIST, 2026-06-08). **ArchLucid and SecureNow** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-126 Rev. 4: SCAP 1.4 — response plan (rank #51)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-126-rev4-scap-1-pin.json`](nist-sp-800-126-rev4-scap-1-pin.json) · **Crosswalk:** [`NIST_SP_800_126_REV4_SCAP_1_PRODUCT_CROSSWALK.md`](NIST_SP_800_126_REV4_SCAP_1_PRODUCT_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#51** context for buyer conversations: Final SCAP 1.4 specification, dated 8 Jun, one day before a strict six-month cut. Included as the machine-readable configuration-assessment contract buyers still cite.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_126_rev4_scap_1_honesty`
- `python3 scripts/ci/check_doc_links.py`
