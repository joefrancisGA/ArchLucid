> **Scope:** Contributor-response plan for H2 rank **#12** — [OMB M-26-15](https://www.whitehouse.gov/wp-content/uploads/2026/06/M-26-15-Execution-of-the-Migration-to-Post-Quantum-Cryptography.pdf) (June 2026). **ArchLucid** customer architecture reviews. Not legal advice and **not** an OMB conformity assessment.

# OMB M-26-15 post-quantum migration — response plan (rank #12)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`omb-m-26-15-pqc-migration-pin.json`](omb-m-26-15-pqc-migration-pin.json) · **Crosswalk:** [`OMB_M_26_15_ARCHITECTURE_REVIEW_CROSSWALK.md`](OMB_M_26_15_ARCHITECTURE_REVIEW_CROSSWALK.md)

**Platform split:** hosted JWT/Entra token sizing — H2 **rank #8** NIST IR 8587 (platform slice; separate PR). **NIST schedules:** rank **#23** IR 8547 — separate future slice.

## Decision

**Do** pin five OMB **customer-workload** themes and document how **sealed architecture packages** support crypto **inventory and drift** questions federal buyers ask.

**Do** train GTM/solutions to say ArchLucid is **evidence packaging and compare** for declared cryptography — not a PQC scanner, not CISA BOD, not OMB reporting.

**Do not** claim ArchLucid **certifies OMB M-26-15 compliance**, **files migration plans with OMB**, or **auto-maps every Azure crypto API** without customer declarations.

## Do not (buyer copy)

- **Do not** promise ML- or agent-driven **full crypto discovery** (see arXiv rank #80 as research only).
- **Do not** merge customer PQC planning with **platform** IR 8587 token work in one compliance sentence.
- **Do not** imply sealed review **is** the agency's official PQC inventory system of record.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Agency PQC plans and inventories | Customer CISO / architect | Crosswalk + honesty tests |
| OMB / NIST memo updates | GTM / security | Re-pin dates and theme labels |
| Package compare for TLS/KV drift | Product | Existing review compare UX |
| Platform PQC JWT budgets | Platform engineering | IR 8587 slice |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_omb_m_26_15_pqc_honesty`
- `python3 scripts/ci/check_doc_links.py`