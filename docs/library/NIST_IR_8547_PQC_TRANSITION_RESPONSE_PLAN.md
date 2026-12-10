> **Scope:** Contributor-response plan for H2 rank **#23** — [NIST IR 8547](https://nvlpubs.nist.gov/nistpubs/ir/2026/NIST.IR.8547.pdf) (October 2026). **ArchLucid** customer architecture reviews. Not legal advice and **not** a NIST conformity assessment.

# NIST IR 8547 post-quantum transition — response plan (rank #23)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-ir-8547-pqc-transition-pin.json`](nist-ir-8547-pqc-transition-pin.json) · **Crosswalk:** [`NIST_IR_8547_ARCHITECTURE_REVIEW_CROSSWALK.md`](NIST_IR_8547_ARCHITECTURE_REVIEW_CROSSWALK.md)

**Related:** rank **#12** OMB M-26-15 — [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md) · rank **#8** platform IR 8587 · rank **#26** EO 14412 — [`EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md`](EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md).

## Decision

**Do** pin five **transition themes** and document honest limits for **cryptography inventory evidence** in sealed reviews.

**Do** point federal buyers to **OMB M-26-15** for agency migration planning while citing **IR 8547** for NIST disallowance horizons.

**Do not** claim ArchLucid **executes PQC migration**, **certifies IR 8547 compliance**, or **replaces** customer crypto discovery programs.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Agency PQC migration plans | Customer CISO / architect | Crosswalk + honesty tests |
| NIST IR updates | GTM / security | Re-pin schedules in theme pin |
| Inventory compare in review | Product | Existing compare UX |
| Platform token PQC budgets | Platform engineering | IR 8587 slice |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_ir_8547_pqc_transition_honesty`
- `python3 scripts/ci/check_doc_links.py`