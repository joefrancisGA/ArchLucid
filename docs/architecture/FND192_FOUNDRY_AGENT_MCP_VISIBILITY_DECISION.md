> **Scope:** FND-192 decision record — whether Reader-role Azure inventory can enumerate Foundry agent definitions, tools, and MCP registrations.
> **Status:** Closed — engineering decision recorded 2026-12-08 (lab capture still optional for a future companion).

# FND-192 — Foundry agent, tool, and MCP visibility

**Created:** 2026-12-08  
**Decision closed (engineering):** 2026-12-08

## Question

Can SecureNow’s existing **Reader-only** Azure inventory collector observe, without a new data plane:

- Azure AI Foundry **agent** definitions
- **Tool** / connection registrations attached to those agents
- **MCP server** endpoints configured for an agent or project

## Why it matters

MCP and tool posture (proposal extension #6) is **not** inferable from `Microsoft.CognitiveServices/accounts` control-plane rows alone. If agents and tools live only in Foundry’s data APIs, FND-186–187 can still tag the **account** and trace **managed identity** blast radius, but **cannot** list tool permissions or MCP targets without a new optional adapter.

## API surfaces checked (2026-12-08)

### Microsoft ARM (documentation review)

Foundry agent infrastructure is modeled as **child resources** of a Cognitive Services account with project management enabled (`allowProjectManagement: true` on `Microsoft.CognitiveServices/accounts`). Representative types (Learn template reference, API versions vary by subscription feature):

| ARM type | Relevance to FND-192 |
| --- | --- |
| `Microsoft.CognitiveServices/accounts/projects` | Project container; `properties.toolControls.allowedTools[]` may include `type`, `serverUrl`, `connectorId` (project-level tool / MCP allow list). |
| `Microsoft.CognitiveServices/accounts/projects/agents` | Agent definitions under a project (per Microsoft template catalog). |
| `Microsoft.CognitiveServices/accounts/projects/applications` | Agentic applications; `properties.agents[]` references agent id/name pairs. |
| `Microsoft.CognitiveServices/accounts/projects/applications/agentDeployments` | Deployed agent versions and protocols. |
| `Microsoft.CognitiveServices/accounts/projects/capabilityHosts` | Connection wiring (AI services, storage, vector store) for agent runtime. |

References: [projects](https://learn.microsoft.com/en-us/azure/templates/microsoft.cognitiveservices/accounts/projects), [applications](https://learn.microsoft.com/en-us/azure/templates/microsoft.cognitiveservices/accounts/projects/applications), [agentDeployments](https://learn.microsoft.com/en-us/azure/templates/microsoft.cognitiveservices/accounts/projects/applications/agentdeployments).

**Not checked in a live subscription:** whether Resource Graph returns these types for a **Reader** principal, whether thin-list rows survive packaging, and whether forensic GET returns full `toolControls` / agent payloads (vs 403 / truncated list).

### SecureNow collector (code review, `master` @ 2026-12-08)

| Check | Finding |
| --- | --- |
| Resource Graph query | Unfiltered `Resources \| project id, name, type, …` in `scripts/azure/ArchLucid.ResourceGraph.helpers.ps1` — **no** type deny-list for Foundry children. Any ARG-visible row can appear in `resources.json`. |
| Foundry-specific collector logic | **None** in `ArchLucid.Integrations.AzureExtractor` (no matches for `accounts/projects`, `agents`, `capabilityHosts`, or MCP). |
| AI workload tagging (FND-185) | `AzureAiWorkloadClassifier` tags only `Microsoft.CognitiveServices/accounts` (parent). Child types such as `…/accounts/deployments` and (by extension) `…/accounts/projects/…` are **explicitly not** AI workloads (`AzureAiWorkloadClassifierTests`). |
| Account-level probes | Content-safety / GPI paths read **`Microsoft.CognitiveServices/accounts`** only (`AgenticAiMcpContentSafetyInventoryProbe`, network expander for account VNet rules and Key Vault links). |
| Forensic ARM JSON (FND-187) | `HostedAzureForensicArmResourceDocumentCollector` GETs resources present in the inventory list (subject to omit rules and GET budget). Cognitive **account** properties are expanded; **project/agent** types have no dedicated property expander or association builder. |
| Product graph edges | **No** MCP, tool-server, or Foundry-agent edges are emitted from inventory today. |

**Repository fixtures:** zero golden inventory rows for `Microsoft.CognitiveServices/accounts/projects` or descendant types (grep across repo, 2026-12-08).

## Verification steps (owner or lab — optional after this decision)

Use [`../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md`](../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md) when a lab subscription is available (`scripts/assurance/analyze_fnd192_foundry_lab_package.py` automates package analysis). Those steps can **confirm or refute** whether Reader collection already carries project/agent rows in `resources.json` / forensic documents. They do **not** reopen FND-192 unless product direction chooses to ship a companion.

## Decision

| Field | Value |
| --- | --- |
| **Decision** | **Not visible** — for SecureNow product purposes, Reader inventory **does not** today expose Foundry agent definitions, tool connections, or MCP registrations in a form operators or AI-06 path evidence can rely on. |
| **Verified by** | Engineering code review + Microsoft ARM documentation survey (no live Azure lab capture in this change-set). |
| **Verified UTC** | 2026-12-08 |
| **Evidence reference** | This document; [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) FND-192; lab runbook above when filled. |

### Rationale (concise)

1. **Operator-visible posture:** SecureNow analysis, GPI lexemes, and AI workload classification are anchored on the **Cognitive Services account** (and classic AI Search / ML workspace types), not Foundry project/agent ARM children.
2. **No guessed tool graph:** Inventory does not infer MCP or tool edges from account SKUs or tags; FND-192 forbids inventing those edges from Resource Graph alone.
3. **ARM ≠ product:** Microsoft publishes ARM types for projects, agents, applications, and `toolControls`; that is necessary but **not sufficient** to call posture “visible” without confirmed Reader/ARG presence **and** a fail-soft consumer. Neither a consumer nor lab proof shipped here.
4. **MCP / tool rules:** Deferred to **AI-06** architecture-pack posture (`agentic-ai-mcp`) and **human assertions** on cited paths, consistent with FND-191 engineering closeout.

### If lab capture later shows project rows in package JSON

Do **not** reopen FND-192. Open a **new** backlog FND for the smallest companion, for example:

- Parse `Microsoft.CognitiveServices/accounts/projects` forensic documents for `properties.toolControls` and surface as **optional** completeness metadata (fail-soft, no synthetic graph edges), or
- Extend flatten/manifest (inventory FND-188/189 family) for Foundry project types once fixtures exist.

## Provisional engineering stance (superseded)

The earlier “assume not visible on control-plane snapshot alone” stance is **superseded** by the formal **Not visible** decision above. **FND-185**–**FND-187** and **FND-191** do not depend on reversing this decision.