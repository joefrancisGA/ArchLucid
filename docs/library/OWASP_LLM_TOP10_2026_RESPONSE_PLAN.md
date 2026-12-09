> **Scope:** Contributor-reference for product, content, and platform owners. Response to rank **#3** in the June–December 2026 publication review. It is not an OWASP certification claim and not a shipped `owasp-llm-top10` policy pack.

# OWASP Top 10 for LLM Applications 2026 — response plan

**Status:** Hold on pack retitle; extend runtime gates and eval fixtures; author AI-01 against the 2026 list.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 3, score 91.

**Publication:** [OWASP Top 10 for LLM Applications 2026](https://genai.owasp.org/resource/owasp-genai-llm-top-10-2026/) (OWASP GenAI, early September 2026). Pair with the separate **Agentic** list when the workload acts through tools; December 2025 Agentic Top 10 is outside the six-month window but still cited by OWASP for acting agents.

## Decision

Do **not** retitle shipped `frameworkMappings` strings from **OWASP LLM Top 10 v1.1** to **2026** until the unshipped **AI-01** pack (`owasp-llm-top10`) is authored and versioned. Do **not** claim architecture-review coverage against the 2026 list today.

Do **align** hosted-platform honesty and deterministic gates with the 2026 emphasis: **prompt injection remains #1**, **excessive agency** rises in priority, **hidden context exposure** replaces bare system-prompt leakage as a named risk, and **unbounded consumption** moved up the list.

## 2026 deltas that matter here

| OWASP 2026 theme | Product surface | Action in this plan |
| --- | --- | --- |
| LLM01 Prompt injection | Platform ingress + evidence intake | Keep precheck/redactor; extend eval fixtures and shared `PromptInjectionPatternSignals` for **hidden context** phrasing |
| Excessive agency (higher rank) | Agent tool allowlists, host-composed ingress | No new scanner; cite shipped **agentic-ai-mcp** pack themes and **M-148** trust boundary — not runtime agency certification |
| Hidden context exposure | Customer documents, RAG, connectors | Treat as **data** that can steer the model; add regression category `hidden_context_exposure` |
| Unbounded consumption | Tenant LLM budget **INV-004** | Document correspondence; no claim that budgets cap all agent spend paths |
| Improper output handling (lower rank) | Output handling in customer apps | AI-01 pack when shipped; not a platform runtime validator today |

## Shipped mappings that stay on v1.1 until AI-01

[`docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json`](../samples/policy-packs/agentic-ai-mcp-rules-v1.json) still cites **OWASP LLM Top 10 v1.1** on several rules (for example LLM07/LLM08 cross-references). That is intentional. AI-01 design spec: [`ai-pack-design-specs/SPEC_AI01_OWASP_LLM_TOP10.md`](ai-pack-design-specs/SPEC_AI01_OWASP_LLM_TOP10.md).

## Platform correspondence (not pack mapping)

| Control | What it does | What it does **not** prove |
| --- | --- | --- |
| `PromptInjectionPatternSignals` + request precheck | Blocks known instruction-override families on agent ingress | Sanitized customer PDFs or proof against adaptive attacks |
| Evidence redactor path | Blocks obvious secrets in eval fixtures | Classification of all tenant content |
| Host-composed ingress; no model tool loop for HTTP/shell/ITSM | **M-115 / M-148** claim boundary | Injection-proof architecture intake |
| Tenant LLM budgets | Hard caps with SQL concurrency (**INV-004**) | All agent frameworks or third-party model spend |

Buyer-safe wording stays in [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) (prompt injection and LLM trust rows).

## Eval regression

Offline cases live under [`tests/eval-datasets/prompt-injection/`](../../tests/eval-datasets/prompt-injection/). Dataset rows use category `hidden_context_exposure`; [`tests/eval-datasets/manifest.json`](../../tests/eval-datasets/manifest.json) enforces `promptInjectionRegression.minTotalCases`, and [`scripts/ci/eval_agent_quality.py`](../../scripts/ci/eval_agent_quality.py) allowlists and validates that category. Unit coverage: `PromptInjectionPatternSignalsTests` in `ArchLucid.Application.Tests`. CI prompt-injection block layer also runs `PromptInjectionExecutableRegressionTests` in `ArchLucid.AgentRuntime.Tests`.

## Work sequence

| Step | Owner | Do | Done when |
| --- | --- | --- | --- |
| 1 | Engineering (this change) | Response plan, SPEC_AI01 2026 target, hidden-context signals + fixtures | Strict eval manifest passes; unit test on signals |
| 2 | Content | Author `owasp-llm-top10-rules-v1.json` from **2026** taxonomy per SPEC_AI01 | Pack in manifest; mappings cite 2026, not v1.1 |
| 3 | Engineering | Refresh agentic pack `frameworkMappings` only when AI-01 ships or explicit cross-reference rules are added | No silent v1.1 string drift mid-pilot |
| 4 | GTM | Procurement answer uses “maps to OWASP LLM risk **categories**” — not “OWASP 2026 certified” | Aligns with SPEC FAQ |

## Buyer wording while the hold is in force

Say: “We align deterministic ingress gates and honest claim boundaries with OWASP-style prompt-injection and agency risks. The dedicated OWASP LLM Top 10 **architecture-review pack** is on the AI-01 backlog and will track the **2026** list when shipped. Shipped agentic rules still reference v1.1 mapping strings until then.”

Do not say: “Fully aligned to OWASP LLM Top 10 2026,” “prompt-injection proof,” or “we sanitize customer documents.”

## Security, scalability, reliability, and cost

**Security:** New patterns are narrow exfiltration families for hidden context; they complement existing override detection and do not weaken redactor or budget gates.

**Scalability:** Regex families remain isolated with short timeouts; eval case count +2 only.

**Reliability:** Missing metadata or failed precheck still fail-closed on agent paths that run precheck.

**Cost:** Unbounded consumption is a tenant budget concern; 2026 ranking reinforces existing **INV-004** messaging, not new spend telemetry in this slice.