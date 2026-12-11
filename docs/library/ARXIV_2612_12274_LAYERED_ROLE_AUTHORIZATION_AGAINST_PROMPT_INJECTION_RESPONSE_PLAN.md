> **Scope:** Contributor-response plan for H2 rank **#70** — [Layered role authorization against prompt injection](https://arxiv.org/abs/2612.12274) (arXiv:2612.12274, 2026-12-08). **SecureNow** buyer honesty. Not legal advice and **not** not an official control baseline and not a product conformity assessment.

# Layered role authorization against prompt injection — response plan (rank #70)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`arxiv-2612-12274-layered-role-authorization-against-prompt-injection-pin.json`](arxiv-2612-12274-layered-role-authorization-against-prompt-injection-pin.json) · **Crosswalk:** [`ARXIV_2612_12274_LAYERED_ROLE_AUTHORIZATION_AGAINST_PROMPT_INJECTION_SECURENOW_CROSSWALK.md`](ARXIV_2612_12274_LAYERED_ROLE_AUTHORIZATION_AGAINST_PROMPT_INJECTION_SECURENOW_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#70** context for buyer conversations: Execution-time role checks are the control, and the prompt is untrusted. Same shape as least-privilege tool use.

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

- `python3 -m unittest scripts.ci.tests.test_arxiv_2612_12274_layered_role_authorization_against_prompt_injection_honesty`
- `python3 scripts/ci/check_doc_links.py`
