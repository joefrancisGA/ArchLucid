> **Scope:** FND-024 continuous asset discovery schedule at exchange-schema scope only.

# FND-024 continuous asset discovery schedule engineering closeout

**Closed:** 2026-12-11  
**Scope:** Discovery freshness SLA, trigger, backpressure, and cost-cap policy exchange schema.

## Delivered

- [ADR 0129](../architecture/adrs/0129-fnd-024-continuous-asset-discovery-schedule.md) (**Accepted**).
- `schemas/architecture/continuous-asset-discovery-schedule/1.0.0.schema.json` and catalog record `architecture.continuous-asset-discovery-schedule`.
- `scripts/integration/fnd024_continuous_asset_discovery_schedule.py` and `scripts/tests/test_fnd024_continuous_asset_discovery_schedule.py`.
- `.github/workflows/fnd024-continuous-asset-discovery-schedule.yml` (`workflow_dispatch`).

## Not claimed

- Always-on cloud discovery jobs, production cron/event executors, or live Azure polling.
- FND-017 live ingest or multi-cloud expansion (**G-OPS-31** / **M-321**).

## Follow-up

Defensive hypothesis and falsification engine (FND-026) is the next open foundations table row after FND-025. Identity privilege and trust graph (FND-023) may still be open in parallel until its engineering closeout lands on master.