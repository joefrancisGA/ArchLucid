> **Scope:** Contributor-reference — how **hosted ArchLucid platform auth** relates to IR 8587 **themes**. **Not** customer IdP conformity, **not** SecureNow inventory evidence.

# NIST IR 8587 — hosted platform auth crosswalk

**Theme pin:** [`nist-ir-8587-token-protection-pin.json`](nist-ir-8587-token-protection-pin.json)

**Existing platform docs (canonical):** [`../security/TRIAL_AUTH.md`](../security/TRIAL_AUTH.md) · [`../security/SCIM_THREAT_MODEL.md`](../security/SCIM_THREAT_MODEL.md) · [`../security/PII_EMAIL.md`](../security/PII_EMAIL.md) · [`SYSTEM_THREAT_MODEL.md`](../security/SYSTEM_THREAT_MODEL.md) (client → API JWT row)

| IR theme (pin id) | IR emphasis (honest paraphrase) | ArchLucid hosted platform (today) | Honest gap |
| --- | --- | --- | --- |
| `forgery-and-misuse` | Validate issuer, audience, lifetime | API **JwtBearer** validation and Entra issuer rules per `TRIAL_AUTH` / deployment config | Customer IdP misconfiguration on **their** tenant is not auto-remediated |
| `theft-and-exfiltration` | Protect bearer tokens in transit and storage | TLS termination; email links avoid embedding JWTs (`PII_EMAIL`) | Browser XSS or operator workstation compromise — out of product boundary |
| `pqc-signature-size` | Larger signatures strain JWT/cookie/header limits | **Watch item:** monitor Entra/Azure guidance before enabling PQC suites in tokens | No claim of production PQC JWT support in this slice |
| `binding-and-replay` | Sender constraining where possible | SCIM replay until revoke documented in `SCIM_THREAT_MODEL`; standard bearer limitations stated | No product-wide DPoP/mTLS token binding asserted here |
| `crypto-agility` | Plan algorithm migration | Platform uses standard OIDC/JWT stacks — agility follows IdP and framework upgrades | Customer crypto inventory (OMB M-26-15, rank #12) is separate |

## Procurement answer (short)

“IR 8587 informs how we **think about hosted sign-in and API tokens** — validation, theft resistance, and upcoming **post-quantum size** constraints. ArchLucid **architecture reviews** do not certify your IdP against IR 8587; SecureNow does not replace token policy assessment on customer Entra tenants.”

## Related publications (same H2 list)

- Rank **#12** OMB M-26-15 — customer **PQC migration plan** on architectures ArchLucid reviews.
- Rank **#7** Microsoft DDR 2026 — identity control-plane narrative (SecureNow path evidence when merged).