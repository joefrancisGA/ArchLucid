> **Scope:** Optional owner/lab steps to confirm whether Reader inventory packages already contain Foundry project/agent ARM rows. FND-192 is **closed** as **Not visible** without this capture; a positive capture triggers a **new** FND for a companion, not a reopen of FND-192.

# FND-192 — Foundry lab capture runbook

**Created:** 2026-12-08  
**Updated:** 2026-12-08 (automation + evidence schema)

## Prerequisites

- Lab subscription with **Azure AI Foundry** project management on a `Microsoft.CognitiveServices/accounts` resource (`kind` / `AIServices`, `allowProjectManagement: true`).
- At least one **project**, one **agent** (or agentic **application**), and one **tool** or MCP allow-list entry (`toolControls.allowedTools` on the project if configured).
- SecureNow collection identity with **Reader** (same role ArchLucid uses for hosted Tier-1 GET inventory).

## Steps

### 1. Collect a package (production parity)

From repo root, using the same path as hosted collection:

```powershell
./scripts/azure/Get-ArchLucidAzurePackage.ps1 -SubscriptionId '<subscription-guid>' -OutputZipPath './out/foundry-lab-package.zip'
```

Optionally scope to the resource group that holds the Foundry account.

### 2. Analyze the ZIP (automated)

```bash
python3 scripts/assurance/analyze_fnd192_foundry_lab_package.py \
  --package-zip ./out/foundry-lab-package.zip \
  --output ./out/fnd192-foundry-lab-capture.json
```

The report uses schema `archlucid.fnd192-foundry-lab-capture.v1` and fills `recordTemplate` fields from `resources.json` and `arm-resource-documents.json` (including spill entries under `arm-resource-documents/spill/`).

Set `companionFndTrigger` to **true** when Foundry child rows appear — that is the signal to open a **new** companion FND (do not reopen FND-192).

### 3. Resource Graph probe (when package has no Foundry children)

As the **same Reader principal** used for collection:

```powershell
./scripts/azure/Invoke-Fnd192FoundryReaderResourceGraphProbe.ps1 -SubscriptionId '<subscription-guid>'
```

If the probe lists `Microsoft.CognitiveServices/accounts/projects` but the package does not, document a **collection gap** (indexing delay, scope, or omit rules) in `notes`.

### 4. ARM GET spot-check (optional)

When you know a project name, record HTTP status for a read-only GET:

`GET https://management.azure.com/subscriptions/{sub}/resourceGroups/{rg}/providers/Microsoft.CognitiveServices/accounts/{account}/projects/{project}?api-version=2025-06-01`

Document **200** vs **403** vs **404** in the record template (`readerGetProject`).

### 5. Commit evidence (optional)

Store redacted JSON under:

`docs/assurance/evidence/fnd192-foundry-lab/<package-sha256-prefix>/fnd192-foundry-lab-capture.json`

Link that path from the companion FND PR. Do not commit customer secrets or MCP tokens.

## Record template

| Field | Value |
| --- | --- |
| Capture UTC | |
| Subscription id | |
| Package SHA-256 | from analyzer `packageSha256` |
| Foundry account resource id | |
| Project resource id(s) | from analyzer `foundryResourceHits` |
| `resources.json` includes project type? | yes / no (`resourcesJsonIncludesProjectType`) |
| Forensic JSON includes `toolControls`? | yes / no / not applicable (`recordTemplate.forensicJsonIncludesToolControls`) |
| Reader GET project | 200 / 403 / 404 |
| Resource Graph child rows | count from probe `childTypeCount` |
| Notes | |

## Related IDs

| ID | Track |
| --- | --- |
| **FND-192** | AI exposure — Foundry visibility decision (**closed**, Not visible) |
| **FND-194** | Inventory — comprehensive collection GET budget / package size (**open**, unrelated) |