> **Scope:** Contributor-reference — how **hosted ArchLucid platform** agent and intake surfaces relate to OpenAI’s **self-replication** disclosure. **Not** customer malware scanning, **not** SecureNow path evidence.

# OpenAI self-replicating injections — hosted platform crosswalk

**Theme pin:** [`openai-self-replicating-injections-pin.json`](openai-self-replicating-injections-pin.json)

**Existing platform docs (canonical):** [`OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md) · [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) · offline cases under [`tests/eval-datasets/prompt-injection/`](../../tests/eval-datasets/prompt-injection/)

| Pin theme id | OpenAI emphasis (honest paraphrase) | Hosted platform (today) | Honest gap |
| --- | --- | --- | --- |
| `replication-through-channels` | Instructions can copy across connectors, files, comments | Agent tool allowlists and ingress regression datasets — not cross-tenant propagation monitoring | No claim of detecting **self-replication** across customer SaaS tenants |
| `document-intake-untrusted` | Untrusted text steers models during retrieval | Customer architecture text, uploads, and wizard intake treated as **data**, not policy | No automatic sanitizer that strips hidden instructions from every customer artifact |
| `outbound-connector-propagation` | Writes can spread payloads to downstream systems | ITSM/boards connectors require configured credentials; human operators approve outbound actions | Connector compromise or over-privileged tokens remain customer configuration risk |
| `research-disclosure-no-incident` | Lab finding; no named production incident in the report | Platform assurance cites **engineering controls**, not OpenAI incident response | Do not imply OpenAI studied ArchLucid production telemetry |
| `separate-from-rank-3-owasp-llm` | OWASP still lists prompt injection #1 | Rank **#3** slice owns OWASP honest-claim wording | This row is **OpenAI research context**, not OWASP certification |

## Procurement answer (short)

“OpenAI’s report is a reminder that **instructions can persist in files and flow through connectors** — the same untrusted-data problem we already describe for **indirect prompt injection**. ArchLucid ships **deterministic ingress gates and regression cases** on the hosted platform, but we **do not** certify your document corpus or promise replication-proof agents.”

## Related publications (same H2 list)

- Rank **#3** OWASP LLM Top 10 2026 — pack and claim-boundary alignment.
- Rank **#14** Mandiant AI risk and resilience — document and retrieval intake narrative.