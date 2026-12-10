> **Scope:** Contributor-reference platform crosswalk for how **hosted ArchLucid** agent and review surfaces relate to ENISA’s **draft** AI-assisted software development advisory. Not customer IDE policy, not SecureNow path engines.

# ENISA AI-assisted software development — platform crosswalk (rank #27)

**Pin:** [`enisa-ai-assisted-software-dev-draft-pin.json`](enisa-ai-assisted-software-dev-draft-pin.json) · **Plan:** [`ENISA_AI_ASSISTED_SOFTWARE_DEV_RESPONSE_PLAN.md`](ENISA_AI_ASSISTED_SOFTWARE_DEV_RESPONSE_PLAN.md)

**Canonical claim boundary:** [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md)

| Theme | ENISA emphasis (honest paraphrase) | Hosted platform (today) | Honest gap |
| --- | --- | --- | --- |
| `functional-code-not-security-evidence` | Generated code can run yet lack secure-by-design rationale | Cloud agents and coding workflows produce diffs; **sealed review** remains the customer's architecture evidence record | No automatic SAST/sign-off on every agent commit |
| `security-in-task-prompt` | Security belongs in the task specification | Operator prompts and tool policies can state constraints; not enforced as a universal customer SDLC | Customer must own secure-coding requirements in their process |
| `security-in-human-review` | Human review must cover security, not only syntax | PR and review UX expect human merge authority; architecture review is a separate sealed package | Agent output can still ship if customer bypasses review |
| `security-in-verification` | Tests and verification gates must include abuse cases | CI, eval datasets, and scoped compile checks on **our** repo — not customer application test suites | We do not run customer production verification pipelines |
| `draft-advisory-separate-from-final` | September 2026 **draft** technical advisory | Pin labels draft status for procurement | Re-pin when ENISA publishes a final advisory |

## Suggested procurement sentence

“ENISA’s **draft** advisory reminds teams that **AI-assisted code can be functionally correct without being secure-by-design**. ArchLucid’s **hosted agents** may help implement changes, but **architecture review** still packages **cited evidence** and **compare/drift** — we **do not** certify ENISA compliance or guarantee secure code from assistants.”