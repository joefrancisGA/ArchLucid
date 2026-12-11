# CW-004 — Stuck-state surface consistency (initial notes)

**Status:** Hypothesis backlog for a blind compare pass — not an observed participant finding.

**Pinned revision:** `82370a0cf6b9519b58578b34f248b4faeff582e5`

## Surfaces compared

| Surface | Entry | Primary CTA pattern |
| --- | --- | --- |
| Home **When you are stuck** | `/` section rows | Links to `/administration/securenow-self-service#{id}` |
| Operator self-service page | `/administration/securenow-self-service` | Step copy + **Open in product** → workload routes |
| Internal note | [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md) | Documents direct workload routes (M-315 reference) |

## Consistency (confirmed in code)

- Section heading **When you are stuck** and lead sentence match between Home and operator page (`SECURENOW_SELF_SERVICE_*` constants).
- Four situation titles align across Home rows, operator steps, and `SELF_SERVICE.md`.
- Step bodies cite the same destinations as M-315: cloud connections, connection status, remediation factory/instances, mailto.

## Open compare questions (CW-004 proper)

1. **Extra hop:** Home never deep-links to workload routes; users always visit the administration self-service page first. Does that help (context) or hurt (M-315 “lands on X” read literally from Home only)?
2. **Ranking step:** Body text names two paths; UI exposes two links with product labels (**Priorities & waves**, **remediation tracker**) — compare against nav labels in [`securenow-nav-labels.ts`](../../../archlucid-ui/src/lib/product-line/securenow-nav-labels.ts).
3. **Free assessment journey:** `/security/public-ip-assessment` uses **snapshot** language; collection journey uses **capture/collection** — legitimate domain split vs terminology drift (tie to CW-003 `J-free-link` / `J-collect`).

## Suggested next capture

Signed-in mock walkthrough checkpoints on Home → self-service → **Open in product** for each step (no opt-in harness today). Until then, **M-315** owner walk is the authoritative human check.

## Owner decisions

None proposed — evidence insufficient for a product change recommendation.