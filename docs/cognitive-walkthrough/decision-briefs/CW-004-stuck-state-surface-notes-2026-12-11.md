> **Scope:** Synthetic compare notes for SecureNow stuck-state surfaces (CW-004). AI hypotheses for facilitator prep; not participant findings and not M-315 closure.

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

1. **Disclosure gate:** **When you are stuck** sits inside the Home **Pilot & evidence** `<details>` block (`securenow-home-guides-disclosure`), not on the default viewport. Synthetic capture: `SECURENOW_STUCK_WALKTHROUGH_CAPTURE=1` / `@cw-stuck` on trunk (**#10786** merged).
2. **Extra hop:** Home rows link to the self-service operator page before **Open in product** reaches workload routes. Does that help (context) or hurt (M-315 “lands on X” read literally from Home only)?
3. **Ranking step:** Body text names two paths; UI exposes two links with product labels (**Priorities & waves**, **remediation tracker**) — compare against nav labels in [`securenow-nav-labels.ts`](../../../archlucid-ui/src/lib/product-line/securenow-nav-labels.ts).
4. **Free assessment journey:** `/security/public-ip-assessment` uses **snapshot** language; collection journey uses **capture/collection** — legitimate domain split vs terminology drift (tie to CW-003 `J-free-link` / `J-collect`).

## Compare outcomes (code + synthetic, 2026-12-11)

| Question | Result | Owner decision |
| --- | --- | --- |
| Disclosure gate | Confirmed: stuck rows are not visible until **Pilot & evidence** opens. `@cw-stuck` clicks the disclosure before capture. **M-315** sheet should tell owners to expand that block first. | None — facilitator note only |
| Extra hop | Home never deep-links to workload routes; it always routes via `/administration/securenow-self-service#{id}` then **Open in product**. Gives NO_GO guardrail + step copy before workload. | Defer — observe M-315 whether the hop helps comprehension |
| Ranking labels | Nav labels (`SECURENOW_NAV_LABELS`) match link text on the ranking step: **Priorities & waves** → `/security/remediation-factory`, **Open remediation tracker** → `/security/remediation-instances`. Body prose and [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md) cite the same paths. | None — aligned |
| Snapshot vs collection | Different journeys (`J-free-link` vs `J-collect` in CW-003); wording differs by design, not a stuck-surface inconsistency. | None — track only if a blind reviewer flags confusion |

## Suggested next capture

All four stuck rows have `@cw-stuck` captures on trunk (collection, connector, ranking, email). **M-315** owner walk remains authoritative.

## Owner decisions

None proposed — evidence insufficient for a product change recommendation.