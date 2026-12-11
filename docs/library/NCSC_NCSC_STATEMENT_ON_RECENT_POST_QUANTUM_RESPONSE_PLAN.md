> **Scope:** Contributor-response plan for H2 rank **#45** — [NCSC statement on recent post-quantum cryptography research](https://www.ncsc.gov.uk/news/ncsc-statement-on-recent-post-quantum-cryptography-research) (UK NCSC, 2026-12-01). **ArchLucid** buyer honesty. Not legal advice and **not** not an NCSC conformity assessment.

# NCSC statement on recent post-quantum cryptography research — response plan (rank #45)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-ncsc-statement-on-recent-post-quantum-pin.json`](ncsc-ncsc-statement-on-recent-post-quantum-pin.json) · **Crosswalk:** [`NCSC_NCSC_STATEMENT_ON_RECENT_POST_QUANTUM_ARCHITECTURE_CROSSWALK.md`](NCSC_NCSC_STATEMENT_ON_RECENT_POST_QUANTUM_ARCHITECTURE_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#45** context for buyer conversations: Official reaction to late-2026 PQC research. Use it to keep architecture commentary aligned with the NCSC reading.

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

- `python3 -m unittest scripts.ci.tests.test_ncsc_ncsc_statement_on_recent_post_quantum_honesty`
- `python3 scripts/ci/check_doc_links.py`
