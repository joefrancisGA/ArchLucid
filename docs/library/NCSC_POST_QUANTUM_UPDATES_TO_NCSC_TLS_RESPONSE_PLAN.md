> **Scope:** Contributor-response plan for H2 rank **#55** — [Post-quantum updates to NCSC TLS guidance](https://www.ncsc.gov.uk/blogs/post-quantum-updates-to-our-tls-guidance) (UK NCSC, 2026-10-15). **hosted platform** buyer honesty. Not legal advice and **not** not an NCSC conformity assessment.

# Post-quantum updates to NCSC TLS guidance — response plan (rank #55)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-post-quantum-updates-to-ncsc-tls-pin.json`](ncsc-post-quantum-updates-to-ncsc-tls-pin.json) · **Crosswalk:** [`NCSC_POST_QUANTUM_UPDATES_TO_NCSC_TLS_PLATFORM_CROSSWALK.md`](NCSC_POST_QUANTUM_UPDATES_TO_NCSC_TLS_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#55** context for buyer conversations: Same-day note on what changed in the TLS guidance for post-quantum algorithms. Read it with the guidance page.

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

- `python3 -m unittest scripts.ci.tests.test_ncsc_post_quantum_updates_to_ncsc_tls_honesty`
- `python3 scripts/ci/check_doc_links.py`
