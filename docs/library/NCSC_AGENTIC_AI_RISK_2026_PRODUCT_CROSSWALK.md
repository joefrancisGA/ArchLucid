> **Scope:** Contributor-reference. Thematic crosswalk from UK NCSC August 2026 agentic-AI interim guidance to ArchLucid and SecureNow. Not a control matrix and not NCSC attestation.

# NCSC agentic AI risk — product crosswalk

**Use with:** [`NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md`](NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md) · **Pin:** [`ncsc-agentic-ai-risk-2026-pin.json`](ncsc-agentic-ai-risk-2026-pin.json)

| Pin theme | NCSC intent (paraphrase) | ArchLucid / SecureNow artifact | Honest limit |
| --- | --- | --- | --- |
| `scale-controls-to-autonomy` | Match controls to agent autonomy | Shipped **`agentic-ai-mcp`** pack + SecureNow privilege / exposure paths — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) | Inventory snapshot — not live autonomy telemetry |
| `sandbox-runtime-boundary` | Constrain agents that act on real systems | Platform **host-composed ingress** (rank #3 table); customer execution sandboxes out of scope | Review records do not prove container isolation |
| `human-accountability` | Named human accountable | Human assertions on findings (for example **FND-190**); adoption checklists in GTM docs | Not HR or regulatory sign-off |
| `beyond-prompt-only-defenses` | More than prompts alone | `PromptInjectionPatternSignals`, eval datasets, **M-115 / M-148** — [`OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md) | Precheck is pattern-based, not adaptive-attack proof |
| `separate-from-enisa-soc-agentic-rank-6` | Distinct from SOC-only agent roadmaps | Link ENISA rank **#6** plan when on `main`; this slice stays NCSC buyer framing | No merged “UK/EU agentic certified” wording |

## Bundled pack anchor

| Pack slug | Manifest | NCSC theme overlap |
| --- | --- | --- |
| `agentic-ai-mcp` | [`bundled-policy-packs-v1.manifest.json`](../../ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/bundled-policy-packs-v1.manifest.json) | Tool boundaries, least privilege, MCP inventory — **thematic** only |

Sample corpus (not bundled): [`docs/samples/policy-packs/agentic-ai-mcp-rules-v1.json`](../samples/policy-packs/agentic-ai-mcp-rules-v1.json) and AI-06 spec [`ai-pack-design-specs/SPEC_AI06_AGENTIC_AI.md`](ai-pack-design-specs/SPEC_AI06_AGENTIC_AI.md) for future sandbox rule families.

## Suggested procurement sentence

“We help you **document** agentic architecture on a committed review package — tool reach, privilege paths, and platform ingress gates — in line with the **spirit** of NCSC’s interim agentic-AI guidance. **You** implement sandboxes, ownership, and operational monitoring on systems we do not control. We **do not** attest to NCSC or substitute for your accountable human owner.”