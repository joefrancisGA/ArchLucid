> **Scope:** Contributor-response plan for H2 rank **#64** — [SP 800-213 Rev. 1: IoT product cybersecurity requirements (draft)](https://csrc.nist.gov/pubs/sp/800/213/r1/ipd) (NIST, 2026-06-24). **ArchLucid** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-213 Rev. 1: IoT product cybersecurity requirements (draft) — response plan (rank #64)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-213-rev1-iot-product-cybersecurity-requirements-draft-draft-pin.json`](nist-sp-800-213-rev1-iot-product-cybersecurity-requirements-draft-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_213_REV1_IOT_PRODUCT_CYBERSECURITY_REQUIREMENTS_DRAFT_DRAFT_ARCHITECTURE_CROSSWALK.md`](NIST_SP_800_213_REV1_IOT_PRODUCT_CYBERSECURITY_REQUIREMENTS_DRAFT_DRAFT_ARCHITECTURE_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#64** context for buyer conversations: Draft federal IoT product requirements. Matters when a review includes connected devices in a federal or healthcare estate.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_213_rev1_iot_product_cybersecurity_requirements_draft_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`
