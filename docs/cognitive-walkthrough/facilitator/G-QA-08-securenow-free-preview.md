# G-QA-08 facilitator — SecureNow Free preview walkthrough

**GTM row:** [G-QA-08](../../go-to-market/GTM_BACKLOG.md) · **Not closed by** mock Playwright or CW synthetic packets.

**Authoritative customer steps:** [Free public IP assessment — customer-facing preview](../../securenow/FREE_PUBLIC_IP_ASSESSMENT.md#customer-facing-preview).

## Purpose

In an **approved preview** environment, witness a signed-in **authorized Free** participant:

1. Open and download the **full architecture diagram** for a **granted** synthetic snapshot.
2. Run the **public IP assessment** for the same snapshot and trace a row to cited inventory.
3. Repeat with **diagram preview disabled** at the server; confirm IP assessment still works.
4. Sign in as a valid Free account **without** the snapshot grant; confirm **neither** deliverable is readable.

## Record (restricted handoff)

| Field | Required |
| --- | --- |
| Build SHA / deployment id | Yes |
| Preview flags (diagram on vs off) | Both configurations |
| Snapshot id / grant id | Yes — not in public docs |
| Diagram download artifact | Yes |
| IP assessment snapshot reference | Yes |
| Ungranted denial behavior | Screenshot or written outcome |
| Reachability claims | Confirm UI does **not** claim live reachability was tested |

## Preflight only (does not complete G-QA-08)

```bash
cd archlucid-ui
MOCK_E2E_SKIP_NEXT_BUILD=1 npx playwright test -c playwright.securenow-free.mock.config.ts
```

[CW-001 synthetic packets](../E2E_INTEGRATION.md) prepare **M-311** teach-back; they do **not** satisfy sign-in, grants, or deployment authorization.

## Related inventory

Route and journey membership: [CW-003 matrix](../inventories/CW-003-securenow-route-matrix-2026-12-11.md) (`J-free-preview`).