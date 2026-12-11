> **Scope:** Contributor-response plan for H2 rank **#73** — [SP 800-126A Rev. 4: SCAP 1.4 component specification updates](https://csrc.nist.gov/pubs/sp/800/126/a/r4/final) (NIST, 2026-06-08). **ArchLucid and SecureNow** buyer honesty. Not legal advice and **not** not a NIST conformity assessment.

# SP 800-126A Rev. 4: SCAP 1.4 component specification updates — response plan (rank #73)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-126-rev4-126a-scap-1-component-specification-pin.json`](nist-sp-800-126-rev4-126a-scap-1-component-specification-pin.json) · **Crosswalk:** [`NIST_SP_800_126_REV4_126A_SCAP_1_COMPONENT_SPECIFICATION_PRODUCT_CROSSWALK.md`](NIST_SP_800_126_REV4_126A_SCAP_1_COMPONENT_SPECIFICATION_PRODUCT_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#73** context for buyer conversations: Annex to SCAP 1.4, same 8 Jun date. Needed only if a future evidence export claims SCAP compatibility.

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

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_126_rev4_126a_scap_1_component_specification_honesty`
- `python3 scripts/ci/check_doc_links.py`
