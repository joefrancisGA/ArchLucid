> **Scope:** SecureNow scenario chooser for fixture walkthroughs. Not customer evidence. Not a starter proof pack. Not an approved offer. Beta remains NO_GO.

# SecureNow scenario chooser

Pick one row and open its pack first. Use the listed fixture or source only. Do not present the fixture as a customer outcome.

| Scenario | Buyer job | Open this | Honest label | Pack |
| --- | --- | --- | --- | --- |
| `public-storage-path` | Show possible public network access on a storage account and how SecureNow ranks a path without claiming an exploit. | [Storyboard beat 2 — Find and inspect](FIXTURE_STORYBOARD.md#beat-2--find-and-inspect), [invented example](BUYER_PROOF_DEMO.md#illustrative-example-invented-never-present-as-customer-outcome) | Fixture, not an observed exploit. | [public-storage-path pack](scenario-packs/public-storage-path.md) |
| `collection-gap` | Show that a missing or stale capture stays visible instead of implying full coverage. | [Storyboard beat 1 — Scope and freshness](FIXTURE_STORYBOARD.md#beat-1--scope-and-freshness) | A gap is not a clean bill of health. | [collection-gap pack](scenario-packs/collection-gap.md) |
| `advisory-cut-no-write` | Show an advisory cut point and that Azure change happens outside SecureNow. | [Storyboard beat 3 — Advisory cut point](FIXTURE_STORYBOARD.md#beat-3--advisory-cut-point), [Engineer action](FIXTURE_STORYBOARD.md#beat-4--engineer-action) | SecureNow does not change Azure. | [advisory-cut-no-write pack](scenario-packs/advisory-cut-no-write.md) |
| `later-capture-not-verified` | Show a later capture that is missing an element and the honest not-verified outcome. | [Storyboard beat 5 — Verify or fail honestly](FIXTURE_STORYBOARD.md#beat-5--verify-or-fail-honestly) | **NOT VERIFIED** | [later-capture-not-verified pack](scenario-packs/later-capture-not-verified.md) |
| `contributor-role-between-snapshots` | Show a unit fixture where removing a Contributor assignment removes probable privilege paths between snapshots. | [SecureNowArchitectTwoSnapshotGoldenFixtureTests.cs](../../ArchLucid.Application.Tests/InfraEvidence/SecureNowArchitectTwoSnapshotGoldenFixtureTests.cs) | Unit fixture, not a sponsor demo. | [contributor-role-between-snapshots pack](scenario-packs/contributor-role-between-snapshots.md) |

## M-312 facilitator dry run

Use this checklist for the five packs above, not for all in-product fixture walks. For each row, record the fixture or source you opened, the expected result, what you saw, and the first missing input or claim you could not support. End the row at the pack's stop condition.

Label what you actually checked as **fixture observed**, **storyboard only**, **source only**, or **blocked**. The Contributor row is a unit fixture. Review its assertions or record its test result, but do not substitute a live Compare captures screen. If an operator screen is unavailable, the storyboard can still be reviewed, but it is not an observed product result.

Keep all five outcomes for the owner walkthrough. A recorded blocker is not a pass, and this checklist does not replace owner acceptance. Do not fill the executive proof packet from this exercise.

## What this chooser does not include

This chooser does not include `templates/starter-proof-packs/`. It does not fill [`EXECUTIVE_PROOF_PACKET_TEMPLATE.md`](EXECUTIVE_PROOF_PACKET_TEMPLATE.md). A fixture walkthrough is not customer evidence.
