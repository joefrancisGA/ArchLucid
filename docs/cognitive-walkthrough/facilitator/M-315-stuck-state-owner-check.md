# M-315 facilitator — SecureNow stuck-state owner check

**GTM row:** [M-315](../../go-to-market/GTM_BACKLOG.md) · **Beta remains NO_GO** until owner executes.

**Source note:** [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md) (four situations).

## Setup

- Product: Security shell, signed-in operator with permissions to open Home and linked destinations.
- Start at **Home** (`/`).
- Open **When you are stuck** (or equivalent Home link to the self-service note).

## Four situations (one pass, no coaching)

For each row, follow only what the UI offers; record **actual URL** landed.

| # | Situation | Pass signal (landing) |
| --- | --- | --- |
| 1 | Collection missing or stale | `/integrations/cloud-connections` |
| 2 | Connector will not finish | `/administration/connection-status` |
| 3 | No ranked path, or not verified | `/security/remediation-factory` and/or `/security/remediation-instances` |
| 4 | Still stuck | `mailto:support@archlucid.net` with subject `SecureNow` |

## Do not

- Open `/administration/support` (Architecture-only surface on Security deployments).
- Treat this sheet as an SLA or promise of response time.

## If a check lands wrong

Route through the product decision gate; link finding to [CW-004](../BACKLOG.md) consistency work if copy/nav diverges from [`SELF_SERVICE.md`](../../securenow/SELF_SERVICE.md).

## Synthetic prep (engineering only)

CW-003 maps routes to **J-stuck**; it does not replace this owner walk.