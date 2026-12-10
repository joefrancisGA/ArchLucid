> **Scope:** Contributor-reference. Thematic crosswalk from OWASP ACS to hosted-platform controls. Not an ACS control matrix.

# OWASP Agent Control Standard — platform crosswalk (rank #15)

**Pin:** [`owasp-agent-control-standard-2026-pin.json`](owasp-agent-control-standard-2026-pin.json) · **Plan:** [`OWASP_AGENT_CONTROL_STANDARD_2026_RESPONSE_PLAN.md`](OWASP_AGENT_CONTROL_STANDARD_2026_RESPONSE_PLAN.md)

| Theme | OWASP ACS intent (paraphrase) | Platform | ArchLucid review | Honest limit |
| --- | --- | --- | --- | --- |
| `runtime-middleware-hooks` | Intercept agent actions at runtime | Ingress precheck + host-composed mutations | Document agent connectors on sealed package | Not customer-app ACS middleware |
| `portable-safety-policy` | Reusable safety policy artifact | Tenant settings + deterministic gates | Policy packs (OWASP LLM themes) | No ACS policy export |
| `tool-allowlist-comparison` | Bound tools and capabilities | **M-115 / M-148** boundary per OWASP LLM plan | agentic-ai-mcp pack references | Not every customer agent runtime |
| `separate-from-llm-top10-rank-3` | Complements LLM Top 10 | Shared ingress families | Rank #3 plan owns AI-01 path | Single sentence must not imply dual certification |
| `evidence-not-acs-conformity-claim` | Standard ≠ proof | Gates reduce classes of abuse | Cited manifest rows only | ACS pin is metadata |

## Suggested procurement sentence

“OWASP’s Agent Control Standard describes **runtime hooks** and **portable agent safety policy**. Our hosted platform uses **host-composed tool allowlists** and **ingress gates** as comparison points — see the rank #15 crosswalk. We **do not** certify against OWASP ACS and we **do not** claim your custom agent implements ACS because you use ArchLucid.”