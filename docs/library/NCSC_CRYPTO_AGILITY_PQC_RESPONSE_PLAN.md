> **Scope:** Contributor-response plan for H2 rank **#43** — [Cryptographic agility as part of PQC migration](https://www.ncsc.gov.uk/blogs/cryptographic-agility-part-of-your-pqc-migration) (UK NCSC, December 2026). **ArchLucid** architecture-review buyer honesty when agility and migration are discussed together. Not legal advice and **not** an NCSC conformity assessment.

# NCSC cryptographic agility and PQC migration — response plan (rank #43)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-crypto-agility-pqc-pin.json`](ncsc-crypto-agility-pqc-pin.json) · **Crosswalk:** [`NCSC_CRYPTO_AGILITY_PQC_ARCHITECTURE_CROSSWALK.md`](NCSC_CRYPTO_AGILITY_PQC_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#39** NCSC urgent PQC notice — [`NCSC_URGENT_PQC_MIGRATION_RESPONSE_PLAN.md`](NCSC_URGENT_PQC_MIGRATION_RESPONSE_PLAN.md) · rank **#12** OMB M-26-15 — [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md) · rank **#23** NIST IR 8547 — [`NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md`](NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md) · rank **#8** NIST IR 8587 — [`NIST_IR_8587_RESPONSE_PLAN.md`](NIST_IR_8587_RESPONSE_PLAN.md).

## Decision

**Do** treat the blog as a **UK buyer signal** that **algorithm agility** (inventory, protocol choice, and a way to change algorithms) belongs **next to** the post-quantum **algorithm swap**, not after it.

**Do** reuse honest **declared cryptography on committed packages** language from OMB and IR 8547 slices without implying ArchLucid **enforces** agility in customer estates.

**Do not** claim **NCSC cryptographic agility certified**, **NCSC endorsed agility**, or **automated algorithm swap** in-product.

## Do not (buyer copy)

- **Do not** imply **NCSC compliant**, **NCSC endorsed**, or **validated by NCSC** for sealed review exports.
- **Do not** state ArchLucid **implements cryptographic agility** or **executes PQC migration** as automated product behavior.
- **Do not** merge UK NCSC agility guidance with US OMB or NIST slices into one **transatlantic PQC compliant** marketing sentence.
- **Do not** promise passive discovery of every cipher suite, protocol downgrade path, or HSM policy in the estate.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Cryptographic agility program | Customer CISO / crypto owner | Crosswalk + honesty tests |
| Declared crypto in review | Product | Manifest + compare UX |
| Urgent PQC notice (rank #39) | GTM | Separate slice — link, do not duplicate |
| Platform token PQC sizing | Platform engineering | Rank **#8** IR 8587 |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_crypto_agility_pqc_honesty`
- `python3 scripts/ci/check_doc_links.py`