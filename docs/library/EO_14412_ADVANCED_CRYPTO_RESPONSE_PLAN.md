> **Scope:** Contributor-response plan for H2 rank **#26** — [Executive Order 14412](https://www.govinfo.gov/app/details/DCPD-202600417) (June 2026). **ArchLucid** customer architecture reviews. Not legal advice and **not** an executive-order conformity assessment.

# EO 14412 advanced cryptographic attacks — response plan (rank #26)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eo-14412-advanced-crypto-policy-pin.json`](eo-14412-advanced-crypto-policy-pin.json) · **Crosswalk:** [`EO_14412_ARCHITECTURE_REVIEW_CROSSWALK.md`](EO_14412_ARCHITECTURE_REVIEW_CROSSWALK.md)

**Related:** rank **#12** OMB M-26-15 execution — [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md) · rank **#23** NIST IR 8547 — [`NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md`](NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md) · platform rank **#8** IR 8587.

## Decision

**Do** position EO 14412 as the **federal policy umbrella** for post-quantum migration questions — with **separate** honesty-tested slices for OMB execution, NIST schedules, and platform token work.

**Do** help GTM explain that federal architecture reviews increasingly ask whether **key establishment** and **digital signatures** have a documented **PQC path** in the customer's declared estate.

**Do not** claim ArchLucid is **EO 14412 compliant**, **implements** the order, or **replaces** agency PQC policy offices.

## Do not (buyer copy)

- **Do not** merge EO 14412, OMB M-26-15, and NIST IR 8547 into one **compliance** sentence — each slice has its own disclaimers.
- **Do not** imply sealed review exports **are** the customer's official EO or OMB filing.
- **Do not** promise passive discovery of every cipher suite or HSM configuration.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Agency PQC policy interpretation | Customer CISO / counsel | Crosswalk + honesty tests |
| OMB migration planning detail | GTM with rank #12 slice | Cross-link only |
| Cryptography inventory in review | Product | Manifest + compare UX |
| Platform JWT/PQC budgets | Platform engineering | Rank #8 IR 8587 slice |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eo_14412_advanced_crypto_honesty`
- `python3 scripts/ci/check_doc_links.py`