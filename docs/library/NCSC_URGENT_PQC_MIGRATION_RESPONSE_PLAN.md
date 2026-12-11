> **Scope:** Contributor-response plan for H2 rank **#39** — [NCSC advises urgent action on migration to post-quantum cryptography](https://www.ncsc.gov.uk/news/ncsc-advises-urgent-action-on-migration-to-post-quantum-cryptography) (UK NCSC, December 2026). **ArchLucid** architecture-review buyer honesty for UK-regulated estates. Not UK government or NCSC attestation, and **not** post-quantum migration execution.

# NCSC urgent post-quantum migration — response plan (rank #39)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-urgent-pqc-migration-pin.json`](ncsc-urgent-pqc-migration-pin.json) · **Crosswalk:** [`NCSC_URGENT_PQC_ARCHITECTURE_CROSSWALK.md`](NCSC_URGENT_PQC_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#38** CISA joint crypto capabilities — [`CISA_JOINT_CRYPTO_CAPABILITIES_RESPONSE_PLAN.md`](CISA_JOINT_CRYPTO_CAPABILITIES_RESPONSE_PLAN.md) · rank **#23** NIST IR 8547 — [`NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md`](NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md) · rank **#12** OMB M-26-15 — [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md) · rank **#26** EO 14412 — [`EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md`](EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md).

## Decision

**Do** treat the notice as a **UK buyer signal** paired with **US PQC memos** the same week — architecture reviews for UK-regulated buyers should be ready to show **where public-key cryptography is declared** on committed packages.

**Do** reuse honest **inventory and compare** language from NIST and OMB slices without merging US and UK publications into one **compliance** claim.

**Do not** claim ArchLucid is **NCSC PQC certified**, **executes migration**, or **replaces** customer crypto discovery or NCSC engagement.

## Do not (buyer copy)

- **Do not** imply **NCSC compliant**, **NCSC endorsed**, or **validated by NCSC** for sealed review exports.
- **Do not** state ArchLucid **implements urgent NCSC timelines** as automated enforcement in-product.
- **Do not** merge UK NCSC, US CISA, OMB, and NIST IR 8547 into one **transatlantic PQC compliant** marketing sentence.
- **Do not** promise passive discovery of every cipher suite, HSM, or legacy protocol in the estate.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| UK PQC migration policy interpretation | Customer CISO / counsel | Crosswalk + honesty tests |
| Cryptography inventory in review | Product | Manifest + compare UX |
| US federal PQC slices | GTM | Ranks **#12** / **#23** / **#38** |
| Platform token PQC budgets | Platform engineering | Rank **#8** IR 8587 |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_urgent_pqc_migration_honesty`
- `python3 scripts/ci/check_doc_links.py`