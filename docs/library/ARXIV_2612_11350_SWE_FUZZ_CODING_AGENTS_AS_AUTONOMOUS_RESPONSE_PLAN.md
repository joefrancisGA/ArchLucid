> **Scope:** Contributor-response plan for H2 rank **#81** — [SWE-Fuzz: coding agents as autonomous software fuzzers](https://arxiv.org/abs/2612.11350) (arXiv:2612.11350, 2026-12-07). **SecureNow** buyer honesty. Not legal advice and **not** not an official control baseline and not a product conformity assessment.

# SWE-Fuzz: coding agents as autonomous software fuzzers — response plan (rank #81)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`arxiv-2612-11350-swe-fuzz-coding-agents-as-autonomous-pin.json`](arxiv-2612-11350-swe-fuzz-coding-agents-as-autonomous-pin.json) · **Crosswalk:** [`ARXIV_2612_11350_SWE_FUZZ_CODING_AGENTS_AS_AUTONOMOUS_SECURENOW_CROSSWALK.md`](ARXIV_2612_11350_SWE_FUZZ_CODING_AGENTS_AS_AUTONOMOUS_SECURENOW_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#81** context for buyer conversations: Coding agents used as fuzzers. Raises supply-chain exposure in architectures that let agents open pull requests.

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

- `python3 -m unittest scripts.ci.tests.test_arxiv_2612_11350_swe_fuzz_coding_agents_as_autonomous_honesty`
- `python3 scripts/ci/check_doc_links.py`
