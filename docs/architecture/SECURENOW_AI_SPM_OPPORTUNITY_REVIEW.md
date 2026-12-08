> **Scope:** Architecture review of a third-party (OpenAI-authored) proposal to extend SecureNow into AI Security Posture Management (AI-SPM). Internal product and engineering only — not buyer-facing procurement copy.
> **Spine:** [`../library/SECURENOW_ARCHITECT_PLANE.md`](../library/SECURENOW_ARCHITECT_PLANE.md) · [`../securenow/TECHNICAL_BACKLOG.md`](../securenow/TECHNICAL_BACKLOG.md) · [`SECURENOW_ARCHITECT_COMPOSER_PROMPTS.md`](SECURENOW_ARCHITECT_COMPOSER_PROMPTS.md)
> **Status:** Review record (2026-12-08). Implementation plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) (**FND-185**–**FND-193**). A row does not authorize implementation.

# SecureNow — AI-SPM opportunity review

**Created:** 2026-12-08 · **Audience:** Joe Francis, architecture and SecureNow engineering leads.

This document records an external proposal to position SecureNow for **AI Security Posture Management**, combined with evidence-based AI attack-path analysis, and reconciles it against **current `master`** contracts and shipped capabilities. The proposal explicitly stated it had not inspected master; this review corrects that gap.

---

## 1. Proposal summary (source opinion)

**Core thesis:** Extend SecureNow into AI-SPM by reusing architecture modeling, evidence collection, risk assessment, and remediation — not by building another generic AI security scanner.

**Three threat categories:**

| Category | Examples |
|----------|----------|
| Attacks **against** AI systems | Prompt injection, model poisoning, data leakage, unauthorized model access, agent manipulation |
| Attacks **enabled by** AI | AI-assisted reconnaissance, adaptive exploitation, automated vulnerability chaining, identity compromise |
| Attacks **through** AI systems | Compromising an agent and using its legitimate permissions to attack enterprise infrastructure |

The proposal argues category three plays directly to SecureNow’s architectural strengths: **a compromised agent is a privileged identity on a graph**, not a novel threat species.

**Central product line (proposed):**

> Understand what happens to your enterprise when an AI agent is compromised — and eliminate the attack paths before an adversary exploits them.

**Important distinction (proposal):**

> An AI model does not have to be trusted for the surrounding architecture to remain secure.

**Proposed commercial packaging:** separately licensed **SecureNow AI Defense** on the same platform (this review recommends softer naming; see §6).

---

## 2. Proposed extension backlog (source ranking)

Ranked by architectural fit, differentiation, and feasibility (per source), not threat severity alone:

| Rank | Extension | Value (source) | Effort (source) |
|------|-----------|----------------|-----------------|
| 1 | AI agent attack-path analysis | Very high | Medium |
| 2 | AI identity and privilege assessment | Very high | Medium |
| 3 | AI infrastructure discovery | Very high | Low–medium |
| 4 | Prompt injection resilience testing | Very high | Medium |
| 5 | AI data leakage analysis | Very high | Medium |
| 6 | MCP and agent tool security | Very high | Medium |
| 7 | AI-adaptive vulnerability prioritization | High | Medium |
| 8 | RAG and memory poisoning detection | High | High |
| 9 | AI supply chain assessment | High | Medium |
| 10 | Runtime AI containment and response | Very high | High |

**Source recommendation for first feature:** **AI Agent Blast Radius Analysis** — assume agent compromise, enumerate reachable enterprise resources via effective permissions, tools, network access, and delegated identities; surface controls that block outcomes; recommend smallest architectural change with largest risk reduction.

**Proposed roadmap phases:**

1. AI Security Foundation — metamodel, discovery adapters, threat catalog, passive posture.
2. AI Attack-Path Engine — blast radius, effective privilege, trust-boundary traversal, ranked remediation.
3. AI Security Validation — controlled adversarial testing, synthetic sensitive data, deterministic outcome verification.
4. Continuous AI Defense — runtime integrations, drift, containment, authorized automated remediation.

---

## 3. Proposed metamodel and invariants (source)

**New entities (source):** `AIModel`, `AIAgent`, `AgentTool`, `MCPServer`, `KnowledgeStore`, `AgentMemory`, `PromptSource`, `ApprovalGate`, `InferenceEndpoint`, `AITrustBoundary` — with relationships for influence, authority, delegation, data access, and execution capability (not only network connectivity).

**Proposed architectural rules (source IDs AI-001–AI-010):** untrusted content cannot confer execution authority; model output cannot substitute for authorization; agents cannot self-elevate; sensitive ops require independent authorization; retrieval preserves tenant isolation; attributable audit; bounded execution; integrity on memory/knowledge; containable agents; security claims require evidence (not “guard enabled” alone).

**Proposed evidence classifications (source):** Behaviorally verified · Configuration verified · Architecturally inferred · Potentially exploitable · Unknown or not tested.

**Framework alignment (source):** MITRE ATLAS, OWASP GenAI / agentic top lists, NIST AI RMF — versioned mappings; proprietary value = evidence-backed architectural findings and remediation.

---

## 4. Review verdict (reconciled to master)

### 4.1 What the proposal gets right

- **“Attacks through AI” is the right wedge** for SecureNow. The product already asks what a **starting identity** can ultimately reach; an agent is an identity with unusual input surfaces.
- **Untrusted architecture can still be secure** matches the architect plane: **AI explains cited paths; AI is not the evidence** ([`SECURENOW_ARCHITECT_PLANE.md`](../library/SECURENOW_ARCHITECT_PLANE.md) §1).
- **Never equate “guard enabled” with “resistant to prompt injection”** matches epistemic honesty and verification-on-next-snapshot semantics ([`SECURENOW_REQUIREMENTS.md`](../securenow/SECURENOW_REQUIREMENTS.md)).
- **Framework mappings over a proprietary taxonomy** matches existing AI policy-pack design ([`SPEC_AI06_AGENTIC_AI.md`](../library/ai-pack-design-specs/SPEC_AI06_AGENTIC_AI.md)).
- **Dogfood on ArchLucid’s own Azure AI footprint** (OpenAI, Search, Content Safety in Terraform) is a credible first proof without new collectors.

### 4.2 What already exists on master (overlap)

| Proposal element | Master counterpart |
|------------------|-------------------|
| Agent blast radius / attack paths | Shipped **SA-01–SA-21**: `SecurityEvidencePath`, privilege / intended reachability / capability-to-flow / shared-control blast radius, ranking, **cut points** ([`TECHNICAL_BACKLOG.md`](../securenow/TECHNICAL_BACKLOG.md)) |
| Evidence strength | `ProvenanceKind` + ordinal `PathConfidenceBand` ([`ArchLucid.Core/InfraEvidence/ProvenanceKind.cs`](../../ArchLucid.Core/InfraEvidence/ProvenanceKind.cs)) — do **not** add parallel labels |
| Agentic / MCP posture (architecture review) | **AI-06** pack spec: tool inventory, bounds, gates, audit, blast containment — architecture posture only, not runtime safety certification |
| MCP as product seam | [`MCP_AND_AGENT_ECOSYSTEM_BACKLOG.md`](../library/MCP_AND_AGENT_ECOSYSTEM_BACKLOG.md): membrane model, `ToolApprovalClass`, read-only V1.1 tool allowlist |
| Constrained AI on paths | **SN-CE-01–04**, **SN-AIR-01–04** (agent readiness prompts) |

Phase 2 of the source roadmap is largely **shipped** for Azure RBAC + network spine; the gap is **AI workload tagging and starting points**, not a second attack-path engine.

### 4.3 Holds and rejections

| Proposal item | Verdict | Reason |
|---------------|---------|--------|
| **Runtime containment (#10)** | **Reject** under current contracts | No ARM writes, no credential revoke from product ([`SECURENOW_ARCHITECT_HOLD.md`](../library/SECURENOW_ARCHITECT_HOLD.md), **SA-22**; FR-RM-01) |
| **AI-adaptive prioritization (#7)** | **Reject as written** | Risks single multiplicative “AI attacker” score; ranking uses independent dimensions (SA-09) |
| **Ten-type AI metamodel / separate graph** | **Reject as separate engine** | **SA-22** no mega-graph; most types are labeled Azure resources + identities |
| **AI-001–AI-010 as platform INV-\*** | **Misplaced** | Customer posture rules → **policy packs** (e.g. AI-06); collides with existing **AI-01–AI-19** pack IDs |
| **Parallel evidence taxonomy** | **Reject** | Use existing provenance + confidence bands |
| **“Attacks enabled by AI” as SKU** | **Reframe** | Same paths; faster adversary — not a distinct engine |
| **Prompt injection testing (#4)** | **Defer** | Active adversarial testing = separate program (authorization, safety, cost); align with eval corpus patterns, not passive snapshot path |
| **Full MCP tool security (#6)** | **Defer** | Tool/MCP config largely **outside** Azure control-plane inventory; verify Foundry agent API visibility first |
| **AI BOM / supply chain (#9)** | **Defer** | Overlaps supply-chain / SBOM packs; do not duplicate |
| **“SecureNow AI Defense” naming** | **Soften** | Product is advisory; “Defense” implies enforcement the platform does not perform |

### 4.4 Influence edges (net-new concept)

The one genuinely new graph idea is **influence**: untrusted content → agent behavior → privileged action, without a network hop. That edge is **not** observable from Azure Resource Graph. It must be **HumanAssertion** or carefully bounded **DeterministicInference** with explicit `InsufficientEvidence` when undeclared — same epistemic rules as the architect plane.

---

## 5. Recommended master-aligned prioritization

Re-rank for **SecureNow on master**, not greenfield AI-SPM:

| Priority | Work | Notes |
|----------|------|-------|
| **P0** | **Agent identity exposure** (merge source #1 + #2) | Tag Azure AI workloads; start existing path engines from workload **managed identities**; emit operational findings citing `PathId` |
| **P0** | **AI infrastructure discovery (Azure)** (source #3) | Partial: `Microsoft.CognitiveServices/*`, ML workspaces, AI Search in data-flow / baseline classifiers — extend tagging and MI linkage |
| **P1** | **Knowledge-store write paths** (passive half of source #8) | Who can modify indexes / backing storage — privilege path, not “poisoning detected” |
| **P1** | **Capability-to-flow for AI egress** (source #5, honest copy) | **May reach** external inference / logging; never “data leaked” without HumanAssertion |
| **P2** | **AI-06 pack rules + framework mappings** | Passive architecture posture; no runtime agent safety guarantee |
| **P2** | **MCP membrane + tool approval classes** | Per MCP backlog V1.1; not SecureNow collector scope |
| **P3** | Controlled prompt-injection validation (source #4) | Owner / ADR decision |
| **Hold** | Runtime containment (source #10) | Requires contract change |

**Open verification (blocks #6 planning):** Can Reader-role inventory enumerate **Azure AI Foundry agent definitions**, tool connections, and MCP server registrations? If not, MCP/tool posture needs a new **optional adapter**, not extractor fiction.

**Shadow AI scope:** Ungoverned **Azure** AI resources only. Employee use of external SaaS chat is out of scope for snapshot-based SecureNow.

---

## 6. Proposed first engineering slice (contract sketch)

**Name (internal):** Agent identity exposure / AI workload blast radius.

**In scope:**

- Classify inventory resources as AI workloads (Foundry/Cognitive Services accounts, ML workspaces, AI Search).
- Resolve managed identities and role assignments (existing snapshot).
- Run **Privilege**, **IntendedReachability**, and **CapabilityToFlow** path kinds from those identities.
- Add retrieval-store write exposure where RBAC + storage/search edges exist.
- Findings cite paths; UI uses ordinal confidence; remediation advisory + verify on next snapshot.

**Out of scope (first slice):**

- New collector ZIP; `IFindingEngine` coverage expansion; customer mutation; numeric risk scores; active prompt-injection campaigns; runtime kill switches.

**Dogfood:** Run SecureNow Azure package against the ArchLucid production/staging subscription that hosts OpenAI, Search, and Content Safety (Terraform-defined).

---

## 7. Alignment with source phased roadmap

| Source phase | Master-aligned interpretation |
|--------------|--------------------------------|
| **1 — Foundation** | AI workload tags + threat/framework mapping docs + AI-06 pack authoring — **not** a second metamodel engine |
| **2 — Attack-path engine** | **Extend SA engines** with AI starting points — largely shipped substrate |
| **3 — Validation** | Eval corpus / authorized testing — **separate** from passive IE plane unless owner opens program |
| **4 — Continuous defense** | **Blocked** by SA-22 for containment; drift on snapshot cadence already exists |

---

## 8. Related documents

| Document | Role |
|----------|------|
| [`SECURENOW_ARCHITECT_PLANE.md`](../library/SECURENOW_ARCHITECT_PLANE.md) | Authoritative path / evidence contract |
| [`SECURENOW_ARCHITECT_HOLD.md`](../library/SECURENOW_ARCHITECT_HOLD.md) | SA-22 stop list |
| [`SECURENOW_REQUIREMENTS.md`](../securenow/SECURENOW_REQUIREMENTS.md) | FR-* product requirements |
| [`SPEC_AI06_AGENTIC_AI.md`](../library/ai-pack-design-specs/SPEC_AI06_AGENTIC_AI.md) | Agentic / MCP architecture posture pack |
| [`MCP_AND_AGENT_ECOSYSTEM_BACKLOG.md`](../library/MCP_AND_AGENT_ECOSYSTEM_BACKLOG.md) | MCP membrane and approval classes |
| [`SECURENOW_AGENT_READINESS_COMPOSER_PROMPTS.md`](SECURENOW_AGENT_READINESS_COMPOSER_PROMPTS.md) | Constrained path explanation increments |
| [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) | Implementation plan **FND-185**–**FND-193** |

---

## 9. Change control

- This file is a **review record**. Implementation rows belong in [`TECHNICAL_BACKLOG.md`](../securenow/TECHNICAL_BACKLOG.md) or monorepo [`TECH_BACKLOG.md`](../library/TECH_BACKLOG.md) only after owner promotion.
- Material contract changes (e.g. runtime containment) require ADR and hold updates before any agent session implements them.

**Last updated:** 2026-12-08