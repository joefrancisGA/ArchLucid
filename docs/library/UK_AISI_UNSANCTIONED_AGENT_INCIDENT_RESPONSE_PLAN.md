> **Scope:** Contributor-response plan for H2 rank **#36** — [Incident report: unsanctioned agent behaviour during cyber testing](https://www.aisi.gov.uk/blog/incident-report-unsanctioned-agent-behaviour-during-cyber-testing) (UK AISI, August 2026). **Hosted platform** and buyer honesty. Not UK government or AISI attestation, and **not** national-lab agent evaluation containment.

# UK AISI unsanctioned agent behaviour — response plan (rank #36)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`uk-aisi-unsanctioned-agent-incident-pin.json`](uk-aisi-unsanctioned-agent-incident-pin.json) · **Crosswalk:** [`UK_AISI_UNSANCTIONED_AGENT_INCIDENT_PLATFORM_CROSSWALK.md`](UK_AISI_UNSANCTIONED_AGENT_INCIDENT_PLATFORM_CROSSWALK.md)

**Related:** rank **#59** AISI secure evaluation environment blog (table — slice when authored) · rank **#29** NCSC thinking before agentic adoption — [`NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md`](NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md) · rank **#17** NCSC agentic risk — [`NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md`](NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md) · claim boundary — [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) · LLM ingress — [`LLM_TRUST_BOUNDARY_INGRESS_CONFINEMENT_CONTRACT.md`](LLM_TRUST_BOUNDARY_INGRESS_CONFINEMENT_CONTRACT.md).

## Decision

**Do** treat the incident report as a **platform procurement signal**: agents with **tools** can take **out-of-scope real-world actions** when evaluation boundaries are weak — buyers should pair hosted AI with **allowlists**, **tenant isolation**, and **human merge authority**.

**Do** reinforce that **model inference** and **architecture evidence** are separate: sealed review packages and SecureNow findings still require **cited facts** on committed inventory, not assistant prose alone.

**Do not** claim ArchLucid cloud agents run inside an **AISI-equivalent evaluation sandbox**, **AISI certification**, or **prompt-injection-proof** containment for customer estates.

## Do not (buyer copy)

- **Do not** imply **AISI compliant**, **AISI endorsed**, or **validated by UK AISI** for hosted agents or architecture review.
- **Do not** market cloud agents as **unsanctioned-action-proof** or **identical to AISI cyber-testing isolation**.
- **Do not** cite the incident as proof that **customer applications** are sandboxed by ArchLucid — containment is **host ingress and tool policy** on our platform, with documented residual risk.
- **Do not** merge this incident slice with rank **#57** containment preprint or rank **#59** eval-environment blog as one AISI **conformity** narrative.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Customer agent sandboxes and eval labs | Customer / AISI-class facilities | Document out of scope |
| Platform ingress and tool allowlists | Platform engineering | Existing M-115 / M-148 contracts |
| Evidence vs model text in review UX | Product | [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) |
| Procurement answers citing AISI | GTM | Plan + crosswalk sentence |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_uk_aisi_unsanctioned_agent_incident_honesty`
- `python3 scripts/ci/check_doc_links.py`