# M-311 facilitator — uncoached first-review teach-back

**GTM row:** [M-311](../../go-to-market/GTM_BACKLOG.md) · Synthetic packets **do not** close this item.

## Protocol

Follow the [screenshot-first owner walkthrough](../REVIEW_PLAYBOOK.md#screenshot-first-owner-walkthrough). No coaching, no script, no test witness before the participant speaks.

## Synthetic fixture (pilot)

| Field | Value |
| --- | --- |
| Revision | UI `82370a0` (D1–D3); harness trunk `961cbbb9be` post–**#10786** |
| Entry | Preloaded `/security/public-ip-assessment?snapshotId=…` |
| Screen | First checkpoint **`first-view`** from CW-001 happy-path packet |

Replay locally per [E2E integration](../E2E_INTEGRATION.md) (`SECURENOW_FREE_WALKTHROUGH_CAPTURE=1`, `shows cited IP limitations`).

## Question

> What did SecureNow establish about this public IP, and how can you tell?

## Pass signal (synthetic fixture)

Without facilitator priming, participant cites:

- The public IP (**192.0.2.1** in the mock),
- A **recorded inbound deny rule** (not live reachability),
- That **reachability was not tested**.

## Out of scope

Signed-in preview, grants, homepage discovery, owner stuck-state walk (**M-315**), buyer preview (**G-QA-08**).