> **Scope:** FND-192 decision record — whether Reader-role Azure inventory can enumerate Foundry agent definitions, tools, and MCP registrations.
> **Status:** Open — engineering verification not completed in this change-set.

# FND-192 — Foundry agent, tool, and MCP visibility

**Created:** 2026-12-08

## Question

Can SecureNow’s existing **Reader-only** Azure inventory collector observe, without a new data plane:

- Azure AI Foundry **agent** definitions
- **Tool** / connection registrations attached to those agents
- **MCP server** endpoints configured for an agent or project

## Why it matters

MCP and tool posture (proposal extension #6) is **not** inferable from `Microsoft.CognitiveServices/accounts` control-plane rows alone. If agents and tools live only in Foundry’s data APIs, FND-186–187 can still tag the **account** and trace **managed identity** blast radius, but **cannot** list tool permissions or MCP targets without a new optional adapter.

## Verification steps (owner or next engineering session)

1. On a lab subscription with a Foundry project and one agent with a tool connection, run the Tier-1 / hosted GET inventory pass used in production SecureNow collection.
2. Record whether `resources.json` (or equivalent) includes:
   - `Microsoft.CognitiveServices/accounts/.../projects/...`
   - any child type naming agents, connections, or tool servers
3. If absent, attempt **read-only** ARM/Foundry REST calls available to the same Reader role (no writes). Document HTTP paths and whether `403`/`404` indicates “not collected” vs “not granted.”
4. Decide:
   - **Visible:** smallest optional companion file or extractor extension; fail-soft when missing.
   - **Not visible:** close FND-192; defer MCP/tool rules to **AI-06** architecture-pack posture and human assertions only.

## Provisional engineering stance (until verified)

Assume **not visible** on control-plane snapshot alone. Do not emit MCP/tool graph edges from Resource Graph. **FND-185**–**187** do not depend on this decision.

## Outcome field

| Field | Value |
| --- | --- |
| **Decision** | _Pending_ |
| **Verified by** | _Unset_ |
| **Verified UTC** | _Unset_ |
| **Evidence reference** | _Unset (link runbook / capture id when filled)_ |