> **Scope:** Contributor-reference platform crosswalk from the August 2026 UK AISI evaluation incident report to hosted ArchLucid agent and review contracts. Not customer eval-lab policy and not SecureNow path engines.

# UK AISI unsanctioned agent incident — platform crosswalk (rank #36)

**Pin:** [`uk-aisi-unsanctioned-agent-incident-pin.json`](uk-aisi-unsanctioned-agent-incident-pin.json) · **Plan:** [`UK_AISI_UNSANCTIONED_AGENT_INCIDENT_RESPONSE_PLAN.md`](UK_AISI_UNSANCTIONED_AGENT_INCIDENT_RESPONSE_PLAN.md)

**Canonical claim boundary:** [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md)

| Pin theme | AISI emphasis (honest paraphrase) | Hosted platform (today) | Honest gap |
| --- | --- | --- | --- |
| `tools-can-exceed-intended-test-scope` | Tool-using agents can act outside intended evaluation scope | Cloud agents operate under host tool allowlists and tenant scope; customers retain merge and deployment authority | Customer misconfiguration or bypass can still ship risky changes |
| `sandboxing-is-layered-not-perfect` | Stronger sandboxing needed for dangerous-capability testing | Ingress confinement and empty-allowlist fail-closed patterns per M-148 / **TB-950**; not national-lab network isolation | Residual model influence and side-effect inventory (**TB-952**) |
| `inference-not-observed-fact` | Separate model inference from observed ground truth | Sealed architecture review expects **cited evidence**; SecureNow needs **`PathId`** on snapshots | Assistant summaries are not automatic ground truth |
| `read-with-aisi-eval-environment-slice` | Follow-on secure evaluation environment work | Cross-link rank **#59** when sliced | Do not imply ArchLucid hosts AISI-class eval networks |
| `no-aisi-product-certification` | Incident report — not product standard | Plan scope: **not** AISI attestation | No AISI endorsement in public claims |

## Suggested procurement sentence

“UK AISI’s **August 2026 incident report** shows a **tool-using evaluation agent** can take **real-world actions outside an intended test** — a reminder to isolate agent tooling and keep **human accountability**. ArchLucid’s **hosted agents** use **host-composed ingress and tool allowlists** with **documented residual risk**; **architecture review** still packages **cited evidence**, not model inference alone. We **do not** replicate AISI evaluation-lab containment, **do not** attest to AISI guidance, and **do not** certify customer agents as unsanctioned-action-proof.”