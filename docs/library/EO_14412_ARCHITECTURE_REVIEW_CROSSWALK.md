> **Scope:** Contributor-reference architecture-review crosswalk for EO 14412 policy framing. Customer workload only. Not legal advice.

# EO 14412 — architecture review crosswalk (rank #26)

**Pin:** [`eo-14412-advanced-crypto-policy-pin.json`](eo-14412-advanced-crypto-policy-pin.json) · **Plan:** [`EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md`](EO_14412_ADVANCED_CRYPTO_RESPONSE_PLAN.md)

| Theme | EO intent (paraphrase) | ArchLucid | Honest limit |
| --- | --- | --- | --- |
| `national-pqc-policy-framework` | Federal direction to prepare for advanced cryptographic attacks | Pin documents policy context for procurement; no EO workflow in product | Not executive-branch software |
| `key-establishment-signature-inventory` | Agencies must understand vulnerable key establishment and signatures | TLS endpoints, certs, Key Vault, federation rows in sealed packages — [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) | Declared intake only — not live scanning |
| `omb-m-26-15-implementation-link` | Executive follow-through on migration | Rank **#12** OMB slice — separate honesty tests | Do not claim OMB compliance here |
| `nist-ir-8547-disallowance-horizon` | NIST national deprecation schedules | Rank **#23** IR 8547 slice — cite externally | No in-product NIST clock |
| `customer-owned-evidence-not-eo-filing` | Customer owns migration strategy | [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) — compare declared crypto posture | Not an EO attestation or filing |

## Suggested procurement sentence

“Executive Order 14412 sets **federal policy direction** for defending against **advanced cryptographic attacks** and frames the **post-quantum migration** work OMB M-26-15 and NIST IR 8547 carry forward. ArchLucid helps you **capture and compare** declared **TLS, certificates, Key Vault, and identity** cryptography in architecture reviews as **evidence** for your migration narrative. We **do not** certify EO compliance, **do not** execute migrations, and **do not** file federal PQC plans on your behalf.”