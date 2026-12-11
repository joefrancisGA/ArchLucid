# M-315 facilitator — SecureNow stuck-state owner check

**GTM row:** [M-315](../../go-to-market/GTM_BACKLOG.md) · **Beta remains NO_GO** until owner executes.

**Source note:** [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md) (four situations).

## Setup

- Product: Security shell, signed-in operator with permissions to open Home and linked destinations.
- Start at **Home** (`/`).
- Open **Pilot & evidence** if **When you are stuck** is not already visible (it lives inside that disclosure on current builds).
- Use the **When you are stuck** section (four rows).

## Four situations (one pass, no coaching)

Home rows land on **`/administration/securenow-self-service#…`** anchors first. From that operator page, each step offers **Open in product** (and a second link for ranking). Record **every URL** visited and whether the participant needed a hint to click through.

| # | Situation | Pass signal (after following visible links) |
| --- | --- | --- |
| 1 | Collection missing or stale | `/integrations/cloud-connections` |
| 2 | Connector will not finish | `/administration/connection-status` |
| 3 | No ranked path, or not verified | `/security/remediation-factory` and/or `/security/remediation-instances` |
| 4 | Still stuck | `mailto:support@archlucid.net` with subject `SecureNow` |

Canonical copy and hrefs align with [`securenow-self-service-copy.ts`](../../../archlucid-ui/src/lib/product-line/securenow-self-service-copy.ts) and [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md).

## Do not

- Open `/administration/support` (Architecture-only surface on Security deployments).
- Treat this sheet as an SLA or promise of response time.

## If a check lands wrong

Route through the product decision gate; link finding to [CW-004](../BACKLOG.md) consistency work if copy/nav diverges from [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md).

## Synthetic prep (engineering only)

CW-003 maps routes to **J-stuck**; it does not replace this owner walk.