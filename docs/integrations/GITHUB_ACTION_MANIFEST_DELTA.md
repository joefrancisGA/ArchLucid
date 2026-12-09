> **Scope:** GitHub Action — manifest delta PR check (ArchLucid) - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


> **Picking a vendor:** [GitHub job summary](GITHUB_ACTION_MANIFEST_DELTA.md) · [GitHub PR comment](GITHUB_ACTION_MANIFEST_DELTA_PR_COMMENT.md) · [Azure DevOps job summary](AZURE_DEVOPS_PIPELINE_TASK_MANIFEST_DELTA.md) · [Azure DevOps PR comment](AZURE_DEVOPS_PIPELINE_TASK_MANIFEST_DELTA_PR_COMMENT.md) · [Azure DevOps server-side](AZURE_DEVOPS_PR_DECORATION_SERVER_SIDE.md)

# GitHub Action — manifest delta PR check

**Audience:** Platform engineers wiring ArchLucid into GitHub pull-request review.

**Purpose:** Surface **`GET /v1/compare`** (structured architecture-package delta between two **finalized** reviews; API: golden-manifest / committed runs) in the Actions job summary so reviewers see added/removed/changed counts without opening the architect workspace first.

**Action path:** [`integrations/github-action-manifest-delta/`](../../integrations/github-action-manifest-delta/) (composite action).

---

## Prerequisites

- Both runs must exist in the **same tenant scope** as the API key and must already have **golden manifests** (committed). Otherwise the API returns **404** — see [`docs/API_CONTRACTS.md`](../library/API_CONTRACTS.md) and [`docs/COMPARISON_REPLAY.md`](../library/COMPARISON_REPLAY.md).
- API key must satisfy **ReadAuthority** (same header as other automation): **`X-Api-Key`**.
- Respect **rate limiting** on `/v1/*` (`429` with backoff). The script performs a **single** GET; heavy matrices should use a dedicated workflow, not per-commit fan-out.

---

## Secrets

Store the API key as a GitHub Actions **secret** (e.g. `ARCHLUCID_READONLY_API_KEY`). **Never** commit keys to the repository. Rotate keys if a workflow log ever captured one.

---

## Example (copy-paste)

Copy the workflow below into your repository (e.g. `.github/workflows/archlucid-manifest-delta.yml`). The ArchLucid monorepo no longer vendors a registered example workflow file.

```yaml
# workflow_dispatch only; wire secrets in your repo — do not commit API keys.
name: archlucid-manifest-delta
on:
  workflow_dispatch:
    inputs:
      api_base_url:
        description: ArchLucid API base URL (no trailing slash)
        required: true
        type: string
      base_run_id:
        description: Baseline committed run id (GUID)
        required: true
        type: string
      target_run_id:
        description: Candidate committed run id (GUID)
        required: true
        type: string
jobs:
  manifest-delta:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
      - name: ArchLucid manifest delta (job summary)
        uses: ./integrations/github-action-manifest-delta
        with:
          api-base-url: ${{ inputs.api_base_url }}
          api-token: ${{ secrets.ARCHLUCID_READONLY_API_KEY }}
          base-run-id: ${{ inputs.base_run_id }}
          target-run-id: ${{ inputs.target_run_id }}
```

---

## Operator deep link

If your hosted architect workspace supports a compare route, pass **`operator-compare-url-template`** so the summary includes a Markdown link. Use literal placeholders **`{baseRunId}`** and **`{targetRunId}`** in the template string.

---

## Related

- [`docs/integrations/GITHUB_ACTION_MANIFEST_DELTA_PR_COMMENT.md`](GITHUB_ACTION_MANIFEST_DELTA_PR_COMMENT.md) — sibling action that posts the same Markdown delta as a **sticky pull-request comment** instead of a job-summary entry.
- [`docs/API_CONTRACTS.md`](../library/API_CONTRACTS.md) — versioning and correlation.
- [`docs/operator-shell.md`](../library/operator-shell.md) — operator compare workflow.
