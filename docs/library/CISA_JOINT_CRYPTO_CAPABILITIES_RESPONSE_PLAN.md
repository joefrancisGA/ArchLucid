> **Scope:** Contributor-response plan for H2 rank **#38** — [Joint statement on recent advances in cryptographic and cybersecurity capabilities](https://www.cisa.gov/news-events/news/joint-statement-recent-advances-cryptographic-and-cybersecurity-capabilities) (CISA, December 2026). **ArchLucid** architecture-review buyer honesty. Not legal advice and **not** a CISA conformity assessment.

# CISA joint crypto and cyber capabilities — response plan (rank #38)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`cisa-joint-crypto-capabilities-pin.json`](cisa-joint-crypto-capabilities-pin.json) · **Crosswalk:** [`CISA_JOINT_CRYPTO_CAPABILITIES_ARCHITECTURE_CROSSWALK.md`](CISA_JOINT_CRYPTO_CAPABILITIES_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#39** NCSC urgent PQC migration (table — slice when authored) · rank **#26** EO 14412 — [`EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md`](EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md) · rank **#12** OMB M-26-15 — [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md) · rank **#23** NIST IR 8547 — [`NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md`](NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md).

## Decision

**Do** treat the joint statement as a **federal buyer signal** issued the same week as **UK post-quantum notices** — useful for **procurement context**, not as a control baseline ArchLucid implements.

**Do** steer architecture reviews toward **declared cryptography** (TLS, certificates, Key Vault, federation) already captured in sealed packages, alongside existing PQC slices for **schedules and policy**.

**Do not** claim ArchLucid **implements** government cryptographic advances, **detects** classified capability shifts, or **certifies CISA joint-statement alignment**.

## Do not (buyer copy)

- **Do not** invent technical requirements from the statement body when the H2 index cites **title and timing only**.
- **Do not** imply **CISA certified**, **CISA compliant**, or **validated by CISA** for architecture review exports.
- **Do not** merge this statement with **EO 14412**, **OMB M-26-15**, and **NIST IR 8547** in one federal **PQC compliant** product claim.
- **Do not** promise passive discovery of every algorithm or offensive capability mentioned in government publications.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Agency crypto / cyber policy interpretation | Customer CISO / counsel | Crosswalk + honesty tests |
| PQC migration execution | Customer engineering | Rank **#12** / **#23** slices |
| Cryptography declared in review | Product | Manifest + compare UX |
| Platform token crypto budgets | Platform engineering | Rank **#8** IR 8587 slice |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_cisa_joint_crypto_capabilities_honesty`
- `python3 scripts/ci/check_doc_links.py`