> **Scope:** Self-assessment of **ArchLucid platform** use of Azure OpenAI, Content Safety, and agent completion paths against OWASP GenAI LLM risk themes (2026 edition) and a narrow MITRE ATLAS slice. Internal security and procurement support only. Not a penetration test, not OWASP certification, and not a SOC 2 or third-party attestation.

> **Spine doc:** [`SYSTEM_THREAT_MODEL.md`](SYSTEM_THREAT_MODEL.md) · **FND-238** closeout: [`../assurance/FND238_ENGINEERING_CLOSEOUT.md`](../assurance/FND238_ENGINEERING_CLOSEOUT.md)

# Platform LLM threat self-assessment

**Recorded:** 2026-12-12. **Products in scope:** ArchLucid hosted API/Worker LLM paths (architecture review agents), not SecureNow customer snapshots.

**Surfaces assessed**

| Surface | Description |
| --- | --- |
| **Agent completion** | `AzureOpenAiCompletionClient` / enforcing wrapper → tenant-scoped architecture runs |
| **LLM batch** | Optional Azure OpenAI Batch transport when `ArchLucid:LlmBatch` is enabled |
| **Content Safety** | `AzureContentSafetyGuard` on configured agent ingress/egress text |
| **Evidence intake** | Customer documents and manifests entering retrieval and agent context (indirect injection) |
| **Engineering agents** | Cursor Cloud Agents and IDE agents changing this repo — see [`../architecture/FND239_CODING_AGENT_DELIVERY_CONTROLS_DECISION.md`](../architecture/FND239_CODING_AGENT_DELIVERY_CONTROLS_DECISION.md) |

Canonical buyer wording for prompt injection and proof scope stays in [`../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md`](../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md) and [`../library/PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](../library/PUBLIC_CLAIM_BOUNDARY_GUIDE.md). This document does not replace those.

---

## OWASP LLM Applications (2026 themes)

Mapping follows [`../library/OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](../library/OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md). Shipped policy-pack strings on **agentic-ai-mcp** still cite **v1.1** until pack **AI-01** ships; that hold is intentional.

| 2026 theme | Platform control (summary) | Executable evidence | Honest limit |
| --- | --- | --- | --- |
| **LLM01 — Prompt injection** | Pattern precheck on agent ingress; optional Content Safety on prompt/response; host-composed agents without model-driven HTTP/shell side effects on the default path | `ArchLucid.AgentRuntime.Tests` — `PromptInjectionExecutableRegressionTests`; `ArchLucid.Application.Tests` — `PromptInjectionPatternSignalsTests`; CI — `scripts/ci/eval_agent_quality.py` prompt-injection block layer; eval fixtures under `tests/eval-datasets/prompt-injection/` | Pattern and fixture coverage only — not proof against adaptive or novel attacks; customer PDFs are not fully sanitized |
| **Excessive agency** (elevated in 2026) | Tool/side-effect surfaces inventory and arch tests; agentic pack **design-time** rules for buyers — not runtime tool blocking for the platform | [`../library/AGENT_SIDE_EFFECT_SURFACE_INVENTORY.md`](../library/AGENT_SIDE_EFFECT_SURFACE_INVENTORY.md); architecture tests cited in `SYSTEM_THREAT_MODEL.md` §5 (TB-950/TB-952) | Platform does not certify least-privilege for **customer** agents; does not enforce Agent 365–style tool control at runtime |
| **Hidden context exposure** (2026) | Same precheck family extended for hidden-context phrasing; indirect adversarial corpora | Category `hidden_context_exposure` in `tests/eval-datasets/manifest.json`; `tests/eval-corpus/adversarial/indirect-*` scenarios | Does not classify or strip all untrusted document content before model call |
| **Unbounded consumption** | Per-tenant LLM budget gate (**INV-004**) | Budget and concurrency enforcement tests in persistence/application layers (see `docs/library/ARCHITECTURE_INVARIANTS.md` INV-004); circuit breakers on OpenAI and Content Safety | Does not cap every auxiliary spend path (e.g. third-party connectors, batch jobs left enabled without operator caps) |
| **Improper output handling** | Schema validation and remediation loop on `AgentResult`; Content Safety on model output when enabled | Agent execution and schema remediation tests; `ContentSafetyEnforcingAgentCompletionClient` wiring in composition tests | Does not validate **customer application** consumers of exported artifacts |
| **Insecure plugin / tool design** (v1.1 LLM07 bridge) | Architecture-review packs describe tool/MCP posture for **reviewed** systems | Shipped **agentic-ai-mcp** rules (design-time); not runtime plugin scanner | No executable enforcement on customer Copilot/Foundry tools |
| **Sensitive information disclosure** (v1.1 LLM06/LLM02 family) | Prompt redaction (`LlmPromptRedaction`), log sanitization | `docs/runbooks/LLM_PROMPT_REDACTION.md`; `LogSanitizer` / audit paths in `SYSTEM_THREAT_MODEL.md` | Redaction lists are not exhaustive; operators must configure Key Vault and MI (**FND-236** closed — MI path for Content Safety and batch) |
| **Model denial of service** | Rate limits, quotas, circuit breakers on LLM and Content Safety | OpenAI circuit breaker registration in host composition; API rate-limit policies | Shared-tenant noisy neighbor depends on operator scaling and INV-004 tuning |
| **Supply chain / model artifact integrity** | Build and dependency CI; signed release discipline | Repo CI workflows; no claim of model-weight scanning | **No executable evidence** for tampering detection on Azure OpenAI weights (Microsoft-operated) |

### Gaps → backlog (not closed in FND-238)

| Gap | Tracking |
| --- | --- |
| OWASP LLM **2026** architecture-review pack for buyers | Pack **AI-01** backlog — [`SPEC_AI01_OWASP_LLM_TOP10.md`](../library/ai-pack-design-specs/SPEC_AI01_OWASP_LLM_TOP10.md) |
| Runtime adaptive red teaming of platform LLM | Not planned; assessment programs **#23/#25** are GTM owner programs, not engineering |
| Automated proof that batch + Content Safety MI works in production | Deploy-time verification; see **FND-236** closeout “not verified” |

---

## MITRE ATLAS (narrow platform slice)

Full defensive mapping is pack **AI-14** (not shipped). This table covers **hosted SaaS LLM operation** only, not customer ML training pipelines.

| ATLAS tactic (summary) | Relevant technique class | Platform posture | Executable evidence |
| --- | --- | --- | --- |
| **Initial access** | Prompt-based manipulation of LLM app | Ingress precheck + admission gates | Same as LLM01 row above |
| **ML attack staging** | Crafted context in retrieved documents | Indirect injection corpora + redactor path | Indirect scenario JSON + regression tests; **no** continuous SOC monitoring |
| **Exfiltration** | Model output or tool channel leaks data | Output Content Safety; export manifests tenant-scoped | Composition and API tenant-isolation tests (ADR 0037); **no** DLP on all export formats |
| **Impact** | Resource exhaustion | INV-004 budgets, breakers | INV-004 enforcement tests |
| **Model evasion / poisoning / extraction** | Attacks on **custom** customer models | Out of scope — platform uses Azure OpenAI managed models | **No executable evidence** on platform code path |

---

## Decision — separate identities for platform agents

**Question:** Should ArchLucid’s own agents run under dedicated Entra **agent identities** (per Entra Agent ID) instead of shared workload managed identities?

**Decision (2026-12-12):** **Defer.** Production today uses workload managed identities (`DefaultAzureCredential`) toward Azure OpenAI and Content Safety (**FND-236**). Moving the platform to per-agent Entra agent identities would require Entra blueprint design, Terraform RBAC per identity, and operational rotation — duplicating work planned for **customer** estates under **FND-229**–**FND-230**. Revisit when **FND-229** lab evidence is positive and an owner approves platform identity segmentation.

**No build** under this decision.

---

## Maintenance

- Revisit after material LLM boundary changes (new tool loops, new external model adapters, or AI-01 pack ship).
- Do not cite this file as “OWASP compliant” or “ATLAS validated” in buyer materials.