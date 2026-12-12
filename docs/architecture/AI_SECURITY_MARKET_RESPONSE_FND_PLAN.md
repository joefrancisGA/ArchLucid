> **Scope:** Proposed FND plan for agent identity, Foundry visibility, AI pack vocabulary, and hardening of the platform's own AI use. Internal engineering only. A row does not authorize implementation, a new Microsoft Graph permission, a release, customer Azure writes, or a second product.
> **Review:** [`../marketing/competitive-intelligence/AI_MAGAZINE_TOP10_AI_SECURITY_SOLUTIONS_2026-12-09_REVIEW.md`](../marketing/competitive-intelligence/AI_MAGAZINE_TOP10_AI_SECURITY_SOLUTIONS_2026-12-09_REVIEW.md)
> **Contracts:** [`../library/SECURENOW_ARCHITECT_PLANE.md`](../library/SECURENOW_ARCHITECT_PLANE.md) · [`../library/SECURENOW_ARCHITECT_HOLD.md`](../library/SECURENOW_ARCHITECT_HOLD.md) · [`../securenow/SECURENOW_REQUIREMENTS.md`](../securenow/SECURENOW_REQUIREMENTS.md) · [`../library/ARCHITECTURE_INVARIANTS.md`](../library/ARCHITECTURE_INVARIANTS.md)
> **Backlog:** [`../ACTIVE_TECHNICAL_BACKLOG.md`](../ACTIVE_TECHNICAL_BACKLOG.md) **FND-229**–**FND-240**

**Engineering closeout (2026-12-12):** **FND-236**, **FND-237**, **FND-238**, **FND-239**, and **FND-240** closed in [PR #10836](https://github.com/joefrancisGA/ArchLucid/pull/10836). Closeouts: [`../assurance/FND236_FND240_ENGINEERING_CLOSEOUT.md`](../assurance/FND236_FND240_ENGINEERING_CLOSEOUT.md), [`../assurance/FND238_ENGINEERING_CLOSEOUT.md`](../assurance/FND238_ENGINEERING_CLOSEOUT.md). Ongoing enforcement: `ci.yml` job `fnd240-platform-ai-hardening` (path lane) plus `workflow_dispatch` workflow `fnd236-fnd240-platform-ai-hardening.yml`. **FND-229**–**FND-235** remain open (lab/owner).

# AI security market response — FND plan

**Created:** 2026-12-12. Proposed. None of these rows is a 1.0 release blocker unless the owner promotes it. The owner directs one FND per session.

This plan turns the December 2026 competitive review into eleven backlog rows in four tracks. Seven rows are decision records or bounded content changes. Four rows change product or infrastructure code.

Two facts drive the plan:

- Microsoft now gives agents their own Entra identities (Entra Agent ID) and sells an agent registry with blast-radius mapping (Agent 365 with Microsoft Defender). SecureNow's AI agent exposure work (**FND-185**–**FND-193**) starts paths from Azure AI resources and their managed identities. It does not yet recognize an agent identity as a starting point.
- The platform calls Azure OpenAI and Azure AI Content Safety itself. Two of those call paths accept only an API key today, and the Terraform that creates the accounts leaves key authentication on.

## Order

| Order | ID | Track | Outcome | Depends on |
| --- | --- | --- | --- | --- |
| 1 | **FND-229** | A | Written decision: can the current collector see Entra agent identities | — |
| 2 | **FND-230** | A | Agent identities become starting points for the existing AI exposure paths | Positive **FND-229** |
| 3 | **FND-231** | A | Written decision: can SecureNow read a customer's Agent 365 inventory read-only | — |
| 4 | **FND-232** | A | One agent case added to the Defender benchmark | **FND-227** first case, **FND-230** |
| 1 | **FND-233** | B | Foundry lab capture run and recorded | — |
| 2 | **FND-234** | B | Foundry project tool controls read into the snapshot | Positive **FND-233** |
| Any | **FND-235** | C | AI packs cover the terms buyers now use | — |
| 1 | **FND-236** | D | Content Safety and LLM batch calls can use Entra authentication | — |
| 2 | **FND-237** | D | Key authentication off on platform-owned AI accounts | **FND-236** |
| Any | **FND-238** | D | Threat self-assessment of the platform's own LLM use | — |
| Any | **FND-239** | D | Review of what coding agents can do to this repository | — |

Tracks are independent. **FND-229**, **FND-231**, **FND-233**, **FND-238**, and **FND-239** produce documents only and can run in any order.

## Shared rules

The shared rules in [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md#shared-rules) apply to every SecureNow row here. In addition:

- **Decide before building.** A visibility question gets a decision record from a lab tenant first. A "not visible" answer closes the row.
- **No new Graph permission without the owner.** A row that needs a permission beyond the scopes the directory companion already documents stops at a decision record. The owner approves the permission and the change to **NFR-03** wording before any collector change.
- **Do not rebuild Agent 365.** Agent registry, ownerless-agent workflow, agent lifecycle, blocking, and runtime tool control belong to Microsoft's product. SecureNow reads what a snapshot holds and ranks paths.
- **Classify on evidence, not names.** An identity is an agent identity only when a collected field says so. A display name that contains "agent" is not evidence.
- **A lab result is one tenant on one date.** Each decision record states the tenant type, the licenses present, the API versions, and the date.

Microsoft facts in this plan come from public Microsoft documentation read on 2026-12-12. Several of the surfaces are in preview. Each decision row verifies them in a lab before anything depends on them.

---

## Track A — Entra Agent ID and Agent 365 (SecureNow)

Terms used in this track:

- **Agent identity:** a service principal that Entra creates for one AI agent. It has no credentials of its own.
- **Blueprint:** the application object that agent identities are created from.
- **Sponsor:** the person or group Entra records as accountable for an agent identity.

## FND-229 — Agent identity visibility decision

**Question:** With today's collector and today's permissions, does a snapshot show that a principal is an Entra agent identity?

**Build:** A decision record under `docs/architecture/`. No product code. In a lab tenant with at least one agent identity that holds an Azure role assignment, record:

1. The `principalType` value on that role assignment as the collector receives it, and the ARM API version the collector used. Microsoft's role assignment schema lists `AgentServicePrincipal` and `AgentUser`. The record states whether the collector's API version returns them or returns `ServicePrincipal`.
2. Whether the directory companion, with its current Graph scopes, returns the agent identity, its blueprint id, and its sponsor.
3. Whether reading those fields needs `AgentIdentity.Read.All` or another scope the collector does not request today.
4. What happens with no agent identities in the tenant. The collector must not warn or fail.

**Reuse:** `HostedAzureArmRoleAssignmentRecord.PrincipalType`, `GetOnlyHostedAzureArmReadClient`, `scripts/azure/ArchLucid.SecurityInventory.helpers.ps1`, and the fail-soft directory companion. Follow the shape of [`FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md`](FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md).

**Done when:**

- The record states one of three outcomes: visible with current permissions, visible only with a named new permission, or not visible.
- Each outcome cites redacted lab evidence with tenant type, licenses, API versions, and date.
- A "new permission" outcome names the permission, who must consent, and what the collector does when consent is absent.
- No collector, graph, or UI change ships under this row.

## FND-230 — Agent identities as AI path starting points

**Question:** What can each agent identity reach in the subscription, on the same evidence rules as every other path?

**Build:** Tag a snapshot principal as an agent identity when the field that **FND-229** found says so. Add those principals to the seeds of the existing AI agent exposure paths. Show blueprint and sponsor only when the snapshot collected them. Show `InsufficientEvidence` when it did not.

**Reuse:** `AiAgentExposureNeighborhoodSeedAugmenter`, `AzureAiWorkloadIdentityBinder`, the existing privilege and capability-to-flow engines, and the **FND-193** oracle with its Python mirror. No new path engine and no new finding engine.

**Done when:**

- A fixture with an agent identity that holds an Azure role produces a path that starts at that identity. Every hop has provenance.
- The same principal without the agent field is not tagged. A principal whose display name contains "agent" is not tagged.
- A snapshot from a tenant with no agent identities gives the same output as before this change.
- A missing sponsor or blueprint shows as an evidence gap. It is not reported as "no sponsor".
- The **FND-193** oracle has at least one agent identity case and one negative control.
- Copy says an identity **may reach** a resource. It does not say an agent is compromised, safe, or governed.

Out of scope: finding agents with no owner, disabling an agent, and any write to Entra.

## FND-231 — Agent 365 inventory companion decision

**Question:** Can SecureNow read a customer's Agent 365 inventory of agents and their tools read-only, and can it join that inventory to principals in the snapshot?

**Build:** A decision record. No product code. In a tenant licensed for Agent 365, record:

1. Whether the package catalog API (`GET /copilot/admin/catalog/packages`) returns agents and connected tool servers to an app that holds `CopilotPackages.Read.All`.
2. Which fields join a catalog entry to an Entra agent identity or service principal. If none do, say so.
3. Which parts of the API are generally available and which are preview.
4. The license a customer needs, and what the API returns without it.

**Reuse:** The decision-record shape from **FND-192** and the fail-soft companion pattern. This row does not add a companion.

**Done when:**

- The record states whether a companion is feasible, feasible only for licensed tenants, or not feasible.
- It states plainly whether catalog entries can be joined to snapshot principals. Without a join, the inventory cannot feed path analysis and the record says that.
- It lists the permission and the consent a customer would have to grant.
- If feasible, it names the follow-up FND to open. It does not start that work.

## FND-232 — Agent case in the Defender benchmark

**Question:** For one agent, does SecureNow reach the same decision as Microsoft's agent blast-radius view, and where do they differ?

**Build:** Add one agent case to the **FND-227** benchmark cohort. Record what Microsoft Defender shows for the agent where the tenant is licensed for it, what SecureNow shows, and the independent adjudication.

**Reuse:** The **FND-227** case format, adjudication rule, and evidence location. No new benchmark harness.

**Done when:**

- **FND-227** has its first adjudicated case before this row starts.
- The case records the Defender view, the SecureNow view, and the adjudicated answer.
- Where the tenant is not licensed for the Microsoft view, the case says "not compared". That is not a pass.
- A SecureNow miss or false path becomes a defect row. The case is not edited to hide it.

---

## Track B — Foundry agents, tools, and MCP registrations (SecureNow)

**FND-192** closed with the answer "not visible" from Reader inventory, and left an optional lab capture. That capture has not been run. This track runs it and acts on the answer. It does not reopen **FND-192**.

## FND-233 — Foundry lab capture

**Question:** In a lab subscription with a Foundry project that has an agent, a tool, and an MCP connection, what does a Reader identity actually receive?

**Build:** Run [`../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md`](../assurance/FND192_FOUNDRY_LAB_CAPTURE_RUNBOOK.md) as written. Store the redacted probe output and the analyzer result under `docs/assurance/evidence/fnd192-foundry-lab/`.

**Reuse:** `scripts/azure/Invoke-Fnd192FoundryReaderResourceGraphProbe.ps1` and `scripts/assurance/analyze_fnd192_foundry_lab_package.py`. No new probe.

**Done when:**

- The capture records one of three outcomes: the rows are in the security inventory package, the rows are in Resource Graph but not in the package, or Reader cannot see them.
- The record states the Foundry project type, region, API versions, and date.
- Secrets, connection strings, and tenant identifiers are redacted before commit.
- A negative result closes this row and leaves **FND-234** unstarted.

## FND-234 — Foundry project tool-control companion

**Question:** Which tools is each Foundry project allowed to use, as far as Reader evidence shows?

**Build:** Only after a positive **FND-233**. Parse the project documents the snapshot already holds for the tool-control fields the capture found, such as `properties.toolControls.allowedTools`. Attach them to the AI workload as observed facts.

**Reuse:** `AzureAiWorkloadClassifier`, the snapshot's forensic documents, and the fail-soft companion pattern.

**Done when:**

- A fixture taken from the **FND-233** capture produces the allowed-tool list on the workload, with provenance `ObservedFact`.
- A project without the fields shows an evidence gap. It does not show "no tools".
- No tool edge or MCP edge is invented from a name, a tag, or a URL.
- A tool list is not described as what an agent did. It is what the project permits.

If **FND-233** is negative, reading agent definitions needs a data-plane role beyond Reader. That needs an ADR and a change to **NFR-03**. This row does not authorize either.

---

## Track C — AI policy packs (ArchLucid)

## FND-235 — AI pack buyer-vocabulary adjustments

**Question:** When a buyer asks about agent identity, agent inventory, or model provenance in the words the market now uses, does an existing pack rule answer?

**Build:** Two steps, in order.

1. A gap table. One row per buyer term, mapped to an existing rule in `agentic-ai-mcp` or `ai-governance-responsible-ai`, or marked as a gap. Terms to test:
   - each agent has its own identity and a named accountable sponsor
   - an inventory of agents, including ones built outside the platform team
   - data-loss controls on agent output and on grounding data
   - runtime detection and response is planned and has an owner
   - sanctioned employee AI use and an egress policy for unsanctioned use
   - model artifact provenance and a bill of materials for models and datasets
   - integrity of agent memory and stored context
2. Rule changes only where the table shows a gap. Reword `agent-auth-002` so it accepts a per-agent identity as well as a managed identity.

**Reuse:** The existing rule schema, the bundled copies under `ArchLucid.Application/Governance/DefaultPolicyPacks/Bundled/`, the pack manifest, and the specs under [`../library/ai-pack-design-specs/`](../library/ai-pack-design-specs/README.md). A term that belongs to a planned pack (AI gateway, training data, red team) is recorded against that spec, not added here.

**Done when:**

- The gap table is committed with each term mapped or marked.
- Rule titles are vendor-neutral. Product names appear only as examples in evidence hints.
- Framework mapping strings follow the hold in [`../library/OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](../library/OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md).
- No new rule has Critical severity. No rule claims the product tests runtime resistance.
- Sample and bundled pack files match, the pack version is raised, and existing pack tests pass without weakened assertions.
- [`../go-to-market/DEFAULT_POLICY_PACKS_V1.md`](../go-to-market/DEFAULT_POLICY_PACKS_V1.md) rule counts are updated.

---

## Track D — Hardening the platform's own AI use (both products)

Evidence on trunk at the time of writing:

- `ArchLucid.AgentRuntime/Safety/AzureContentSafetyGuard.cs` builds its client from an API key only.
- `ArchLucid.Host.Composition/Startup/Modules/Agents/LlmBatchCompositionModule.cs` refuses any authentication mode except `ApiKey`.
- No `azurerm_cognitive_account` under `infra/` sets `local_auth_enabled`, so key authentication stays on by default.
- `AzureOpenAiCompletionClient` already has a managed-identity path, and the workload identities already hold the "Cognitive Services OpenAI User" role.

## FND-236 — Entra authentication for the Content Safety guard and LLM batch transport

**Question:** Can every platform-owned call to Azure AI services run without a stored API key?

**Build:** Add a token-credential path to the Content Safety guard and to the LLM batch transport, selected by configuration. Keep the key path for connections where a tenant supplies its own key.

**Reuse:** The managed-identity construction in `AzureOpenAiCompletionClient` and the existing options classes. No new credential abstraction.

**Done when:**

- Both paths run with a managed identity in a test that uses a fake credential, and with a key as before.
- An unknown authentication mode fails at startup with a clear message.
- The role each path needs is assigned in Terraform to the workload identity, scoped to the account.
- No key or token appears in logs. An existing log-redaction test covers the new path, or a new one is added.
- Operator documentation states which mode production uses.

## FND-237 — Key authentication off on platform-owned AI accounts

**Question:** If a platform API key leaked, would it still work?

**Build:** Set `local_auth_enabled = false` on the Azure OpenAI and Content Safety accounts the platform's Terraform creates. Add a Terraform check that fails when a platform-owned account has key authentication on. Evaluate the Azure AI Search service separately and record the result.

**Reuse:** The check-block pattern in `infra/terraform-securenow-in-tenant/checks.tf`.

**Done when:**

- **FND-236** is merged and deployed first. Turning keys off earlier breaks the guard and batch paths.
- `terraform validate` passes for each changed root, and the check fails on a negative fixture.
- For accounts that Terraform references but does not create, a recorded command output shows key authentication is off on the live account.
- Tenant-supplied connections are unaffected and a test shows that.
- The rollback step is written down.

## FND-238 — Threat self-assessment of the platform's own LLM use

**Question:** Against the OWASP LLM Top 10 and MITRE ATLAS, which threats to the platform's own LLM features have a tested control, which have a design-only control, and which have none?

**Build:** One document under `docs/security/`. One row per threat, with the control, a link to the test or guard that proves it, and the honest limit. Include one decision: whether the platform's own agents should run under separate identities. No build under this row.

**Reuse:** [`../security/SYSTEM_THREAT_MODEL.md`](../security/SYSTEM_THREAT_MODEL.md), the existing crosswalks in `docs/library/`, and the prompt-injection section of [`../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md`](../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md). Do not restate them.

**Done when:**

- Every row links to executable evidence or says "no executable evidence".
- A gap becomes a backlog row. It is not fixed inside this row.
- The document makes no certification, attestation, or penetration-test claim.
- The claim-consistency and compliance-posture doc guards pass.

## FND-239 — Coding-agent delivery controls review

**Question:** What can a coding agent do to this repository and its deployments without a human, and is each of those powers intended?

**Build:** A decision record. List each agent entry point (Cursor commands, Cloud Agents, the batch-merge script), the credentials and MCP connections it holds, whether it can push, open, or merge a pull request, and which branch protections and required checks stand between it and `master`.

**Reuse:** [`../engineering/AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md`](../engineering/AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md), `.cursor/hooks.json`, and `scripts/agent/al-merge-open-prs.ps1`. No new enforcement under this row.

**Done when:**

- Each entry point has a row with its powers and the control that limits each one.
- Branch protection and required checks are recorded from the live repository settings, with the date.
- Each unintended power becomes a backlog row.
- Merge authority and existing rules are unchanged by this row.

## FND-240 — AI account list-keys control-to-data paths

**Question:** When a principal holds Contributor or Owner on an Azure OpenAI or AI Search account with key authentication enabled, does SecureNow show that they may reach the data plane via list-keys?

**Build:** Extend `AzureInventoryControlToDataConversionResolver` for `Microsoft.CognitiveServices/accounts` and `Microsoft.Search/searchServices` using `disableLocalAuth` from the snapshot. Collect `disableLocalAuth` in the inventory expander when present. No new engine.

**Reuse:** `AzureInventoryControlToDataConversionEdgeMapper`, existing privilege path materialization, and the Event Grid / Storage list-keys pattern.

**Done when:**

- Contributor or Owner on a cognitive account with `disableLocalAuth` false produces a control-to-data edge with qualifier `cognitive-list-keys-local-auth-enabled` or `cognitive-list-keys-local-auth-platform-default`.
- `disableLocalAuth` true produces no list-keys edge.
- Search services use parallel qualifiers with the `search-list-keys-` prefix.
- Unit and materializer regressions cover a positive and a negative case.
- Copy still says **may reach**; it does not claim a key was retrieved.

---

## Design considerations

| Concern | Position |
| --- | --- |
| Security | Tracks A and B stay read-only. Any new Graph permission needs owner approval and a requirements change. Track D removes long-lived keys from platform-owned AI calls. Tenant isolation (ADR 0037) is untouched. |
| Scalability | Agent identities are extra seeds on existing bounded neighborhoods. No tenant-wide graph is built, in line with the SA-22 hold. |
| Reliability | New collector inputs are fail-soft. A missing permission or license yields an evidence gap and a warning, never a failed snapshot. **FND-237** is ordered after **FND-236** so no call path loses its credential. |
| Cost | Decision rows need a lab tenant. **FND-231** and **FND-232** need Agent 365 licenses in that tenant. No new Azure service is introduced. |

## Not in this plan

- **Employee use of SaaS AI tools.** Detecting it needs a network, endpoint, or browser sensor. SecureNow reads Azure snapshots and has none. **FND-235** covers the policy question in a pack rule. Detection is not planned.
- **Runtime detection, model scanning, and automated red teaming.** These are separate product categories. No row here starts them.
- **Independent attestation and third-party penetration testing.** These are tracked on the GTM backlog and are not engineering rows.

## Alternatives set aside

- **Build agent identity support without a decision row.** Rejected. The collector's API version and scopes decide what is visible, and that is unverified.
- **Request `AgentIdentity.Read.All` now.** Rejected. It widens the permission ask for every customer before the lab shows it is needed.
- **Build an agent registry in SecureNow.** Rejected. Microsoft ships one, and SecureNow's value is path evidence across identities and resources.
- **Disable key authentication first.** Rejected. Two call paths would stop working.
