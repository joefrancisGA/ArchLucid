> **Scope:** Contributor-response plan for H2 rank **#15** — [OWASP Agent Control Standard (ACS)](https://genai.owasp.org/resource/agent-control-standard-acs/) (September 2026). **Platform** surface (comparison to hosted controls). Not an OWASP ACS conformity assessment.

# OWASP Agent Control Standard 2026 — response plan (rank #15)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`owasp-agent-control-standard-2026-pin.json`](owasp-agent-control-standard-2026-pin.json) · **Crosswalk:** [`OWASP_AGENT_CONTROL_STANDARD_2026_PLATFORM_CROSSWALK.md`](OWASP_AGENT_CONTROL_STANDARD_2026_PLATFORM_CROSSWALK.md)

**Related (rank #3):** [`OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md) — LLM application risks and eval regressions.

## Decision

**Do** pin five ACS **comparison themes** and document how **host-composed tool allowlists** and ingress gates relate to OWASP’s agent-control vocabulary — as **honest limits**, not ACS certification.

**Do** point buyers at [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) and the rank #3 plan for prompt injection and excessive agency.

**Do not** claim **OWASP ACS compliance**, that hosted agents are **ACS conformant**, or that ArchLucid reviews **validate** ACS middleware hooks in customer applications.

## Why this shape

ACS is a **portable standard** for agent runtime policy. ArchLucid’s platform already emphasizes **deterministic allowlists** and **host-composed** mutation paths (see rank #3 correspondence table). The honest response is a **comparison crosswalk**, not implementing or certifying the full ACS middleware model in this slice.

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_owasp_agent_control_standard_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`