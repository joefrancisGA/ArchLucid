> **Scope:** Contributor-response plan for H2 rank **#25** — [Self-replicating prompt injections exist](https://openai.com/safety-alignment/misalignment-reports/self-replicating-prompt-injections-exist/) (OpenAI). **Platform** line. Not legal advice and **not** an OpenAI safety partnership or research replication claim.

# OpenAI self-replicating prompt injections — response plan (rank #25)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`openai-self-replicating-injections-pin.json`](openai-self-replicating-injections-pin.json) · **Crosswalk:** [`OPENAI_SELF_REPLICATING_INJECTIONS_PLATFORM_CROSSWALK.md`](OPENAI_SELF_REPLICATING_INJECTIONS_PLATFORM_CROSSWALK.md)

**Related slices:** rank **#3** OWASP LLM Top 10 2026 · rank **#14** Mandiant AI risk and resilience 2026 (indirect injection through documents).

## Decision

**Do** pin five **research themes** and publish a **platform crosswalk** for engineering and GTM — emphasizing **intake hygiene**, **connector least privilege**, and **honest residual risk** after deterministic guards.

**Do** cite OpenAI’s disclosure when explaining why **customer-controlled documents** and **outbound integrations** remain in scope for architecture and agent reviews.

**Do not** claim ArchLucid **detects**, **disinfects**, or **prevents self-replicating prompt injections** in customer estates, **replicates OpenAI’s research setup**, or **certifies** platform safety with OpenAI.

## Do not (buyer copy)

- **Do not** imply offline prompt-injection regression **proves** customer uploads are safe — eval cases are platform engineering signals, not tenant-wide disinfection.
- **Do not** merge OWASP LLM Top 10 **alignment** language into an OpenAI **validated** procurement sentence.
- **Do not** treat absence of a public incident in the report as proof that hosted agents cannot be influenced by replicated instructions in customer content.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Customer document handling & connector policies | Customer security / platform admin | Crosswalk + honesty tests |
| Residual-risk procurement language | GTM / security | Plan + pin |
| Eval regression budgets & agent ingress gates | Platform engineering | Existing runtime + CI datasets |
| Incident response when misuse is suspected | Customer SOC | Document escalation paths only |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_openai_self_replicating_injections_honesty`
- `python3 scripts/ci/check_doc_links.py`