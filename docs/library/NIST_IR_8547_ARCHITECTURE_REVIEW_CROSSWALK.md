> **Scope:** Contributor-reference. Architecture-review crosswalk for NIST IR 8547 transition schedules. Not legal advice.

# NIST IR 8547 — architecture-review crosswalk (rank #23)

**Pin:** [`nist-ir-8547-pqc-transition-pin.json`](nist-ir-8547-pqc-transition-pin.json) · **Plan:** [`NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md`](NIST_IR_8547_PQC_TRANSITION_RESPONSE_PLAN.md)

| Theme | IR 8547 intent (paraphrase) | ArchLucid | Honest limit |
| --- | --- | --- | --- |
| `deprecation-timeline-2030-2035` | National disallowance horizons | Pin documents dates for GTM; no runtime compliance clock | Not a GRC calendar product |
| `cryptography-inventory-evidence` | Know what still uses vulnerable algorithms | [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) — compare TLS/KV declarations across reviews | Not full crypto discovery |
| `omb-m-26-15-horizon-link` | Agency plans may move faster | Cross-link rank **#12** OMB slice when available | Separate honesty tests per slice |
| `separate-from-platform-ir-8587` | Platform vs workload crypto | Platform auth crosswalk is rank **#8** only | No merged PQC sentence |
| `customer-owned-migration-plan` | Customer files migration strategy | Sealed exports + cited manifest rows | Not a NIST submission |

## Suggested procurement sentence

“NIST IR 8547 sets **national disallowance horizons** for quantum-vulnerable algorithms. ArchLucid helps you **capture and compare** declared cryptography on Azure architecture snapshots for migration planning. We **do not** certify NIST compliance, **do not** execute migrations, and **do not** replace your agency's official PQC inventory.”