> **Scope:** Contributor-reference. Thematic crosswalk from OMB M-26-15 to ArchLucid architecture-review evidence. Customer workload only.

# OMB M-26-15 — architecture review crosswalk (rank #12)

**Pin:** [`omb-m-26-15-pqc-migration-pin.json`](omb-m-26-15-pqc-migration-pin.json) · **Plan:** [`OMB_M_26_15_PQC_RESPONSE_PLAN.md`](OMB_M_26_15_PQC_RESPONSE_PLAN.md)

| Theme | OMB intent (paraphrase) | ArchLucid artifact | Honest limit |
| --- | --- | --- | --- |
| `hi-impact-hva-migration-plan` | Documented migration for priority systems | Sealed review record + committed package — [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) | Customer authors and owns the plan PDF |
| `cryptography-inventory-in-review` | Know where public-key crypto is used | Manifest rows for TLS endpoints, certificates, Key Vault, identity federation declared in intake | No passive discovery of all ciphersuites |
| `algorithm-agility` | Change algorithms over time | Package version compare / drift between review runs — [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) | Does not execute algorithm rotation |
| `separate-from-platform-ir-8587` | Cloud provider token protection | H2 rank **#8** NIST IR 8587 platform slice (not customer workload PQC inventory) | ArchLucid host ≠ customer HI/HVA estate |
| `nist-ir-8547-horizon` | NIST deprecation timelines | Cite externally in procurement; rank #23 slice when authored | No in-product NIST schedule engine |

## Suggested procurement sentence

“OMB M-26-15 expects agencies to **inventory** public-key cryptography and **plan** migration on high-impact systems. ArchLucid helps you **capture and compare** what your architecture package already declares — TLS, certificates, Key Vault, identity flows — as **review evidence**. We **do not** certify OMB compliance or replace your official PQC inventory.”