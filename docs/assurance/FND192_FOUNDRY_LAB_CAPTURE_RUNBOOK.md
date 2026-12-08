> **Scope:** Optional owner/lab steps to confirm whether Reader inventory packages already contain Foundry project/agent ARM rows. FND-192 is **closed** as **Not visible** without this capture; a positive capture triggers a **new** FND for a companion, not a reopen of FND-192.

# FND-192 — Foundry lab capture runbook

**Created:** 2026-12-08

## Prerequisites

- Lab subscription with **Azure AI Foundry** project management on a `Microsoft.CognitiveServices/accounts` resource (`kind` / `AIServices`, `allowProjectManagement: true`).
- At least one **project**, one **agent** (or agentic **application**), and one **tool** or MCP allow-list entry (`toolControls.allowedTools` on the project if configured).
- SecureNow collection identity with **Reader** (same role ArchLucid uses for hosted Tier-1 GET inventory).

## Steps

1. Run production-parity collection: hosted Azure extractor / `Get-ArchLucidAzurePackage.ps1` against the lab subscription (or subscription + RG scope that contains the Foundry account).
2. Open packaged `resources.json` (or equivalent normalized resource list). Search for:
   - `Microsoft.CognitiveServices/accounts/` **and** `/projects/`
   - Types: `…/projects`, `…/projects/agents`, `…/projects/applications`, `…/projects/capabilityHosts`
3. If rows exist, open matching **forensic ARM JSON** entries (FND-187 documents). Confirm whether `properties.toolControls`, agent references, or connection IDs are present or redacted.
4. If rows are **absent**, run read-only probes as the same Reader principal:
   - Resource Graph: `Resources | where type hasprefix 'Microsoft.CognitiveServices/accounts/' | project id, type`
   - ARM GET: `.../providers/Microsoft.CognitiveServices/accounts/{account}/projects/{project}` (document HTTP status: 200 vs 403 vs 404).
5. Store evidence: package hash, subscription id, capture UTC, and whether project/agent types appeared. Link from a future companion FND PR.

## Record template

| Field | Value |
| --- | --- |
| Capture UTC | |
| Subscription id | |
| Foundry account resource id | |
| Project resource id(s) | |
| `resources.json` includes project type? | yes / no |
| Forensic JSON includes `toolControls`? | yes / no / not applicable |
| Reader GET project | 200 / 403 / 404 |
| Notes | |