> **Scope:** Contributor-response plan for H2 rank **#84** — [Sandboxed agents discover hardware side channels](https://arxiv.org/abs/2612.10130) (arXiv:2612.10130, 2026-12-06). **hosted platform** buyer honesty. Not legal advice and **not** not an official control baseline and not a product conformity assessment.

# Sandboxed agents discover hardware side channels — response plan (rank #84)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`arxiv-2612-10130-sandboxed-agents-discover-hardware-side-channels-pin.json`](arxiv-2612-10130-sandboxed-agents-discover-hardware-side-channels-pin.json) · **Crosswalk:** [`ARXIV_2612_10130_SANDBOXED_AGENTS_DISCOVER_HARDWARE_SIDE_CHANNELS_PLATFORM_CROSSWALK.md`](ARXIV_2612_10130_SANDBOXED_AGENTS_DISCOVER_HARDWARE_SIDE_CHANNELS_PLATFORM_CROSSWALK.md)

## Decision

**Do** treat the publication as H2 rank **#84** context for buyer conversations: Sandbox-escape research via side channels. A sandbox is a layer with a residual, which matches the AISI incident write-up.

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

- `python3 -m unittest scripts.ci.tests.test_arxiv_2612_10130_sandboxed_agents_discover_hardware_side_channels_honesty`
- `python3 scripts/ci/check_doc_links.py`
