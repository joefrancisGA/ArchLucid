> **Scope:** ADR 0129 — FND-024 continuous asset discovery schedule exchange (policy schema only).

# ADR 0129: FND-024 continuous asset discovery scheduler

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 through FND-023 define topology, temporal, attack-path, control, sensitivity, and identity trust exchange documents. The active backlog row **FND-024** asks for freshness SLAs, event-driven updates, backpressure, and cost caps for continuous asset discovery.

**G-OPS-31** / **M-321** already gate **live** architecture-graph ingestion and always-on production scheduling on an owner validation cohort. FND-017 ingestion adapters transferred to GTM for that reason. This ADR closes **FND-024** at a read-only **schedule policy** exchange that names SLAs, triggers, backpressure, and caps without operating a scheduler.

## Decision

Accept **`schemas/architecture/continuous-asset-discovery-schedule/1.0.0.schema.json`**, catalog record `architecture.continuous-asset-discovery-schedule`, and reference builder `build_continuous_asset_discovery_schedule_document` in `scripts/integration/fnd024_continuous_asset_discovery_schedule.py`.

**Policy rules (v1.0.0):**

- `freshnessSlas` name `targetKind`, `maxAgeSeconds`, and `priority`.
- `triggers` support `cron`, `event`, and `manual` kinds with conditional required fields.
- `backpressurePolicy` caps concurrency and queue depth with an explicit `deferralStrategy`.
- `costCaps` bound API calls and resource hours per period.
- Optional `discoveryLanes` name provider and scope; `offline_fixture` lanes are valid for engineering without live cloud credentials.
- Documents are `readOnly=true` policy artifacts, not running jobs.

**Explicit non-decisions:** no always-on cloud discovery executor, no FND-017 live ingest (**G-OPS-31**), no AWS/GCP expansion authorization, no Terraform apply of production schedulers.

## Consequences

- **Positive:** FND-024 engineering row closes at schedule-policy schema scope; FND-025 threat-intel contracts can reference discovery freshness targets.
- **Follow-up:** Production scheduler deployment and live multi-cloud discovery remain owner/GTM decisions under **G-OPS-31** / **M-321**.