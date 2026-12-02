> **Scope:** TB-1358 contributor acceptance contract for the default Core Pilot first session. This is a walkthrough rubric, not a release certification or a claim that every row has been exercised. The [M-242 buyer guidance](../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md#core-pilot-happy-path-m-242) remains the buyer-facing narrative.

# Core Pilot first-session acceptance matrix

The default path starts an **Authority review** from New architecture review, follows progress and evidence, finalizes the review, then opens the **Sponsor packet** inside the finalized review. An architecture draft, sample review, or AgentTask is not an equivalent substitute. Optional Operate tools and support diagnostics are not first-session prerequisites.

## What each state must show

Evaluate the state of one tenant-owned review at a time. Where no review is known, use workspace-scoped guidance. Separate three facts: the review was finalized, the export action is available, and an export was actually produced. None proves the next.

| Case | Starting condition | Expected primary guidance | Fail the case if |
| --- | --- | --- | --- |
| CP-01 · New workspace | The scoped review check succeeds and finds no tenant review. | Home points to **Start review** and opens New architecture review. Intake is current. Future checkpoints are **Upcoming** and cannot be opened from the strip. | Home teaches the AgentTask create → execute → commit loop as an equal default, reports a blocker for an unreached step, or links to an empty sponsor dashboard as if a report exists. |
| CP-02 · Intake only | The user is on New architecture review, has a draft, or is viewing a sample. No tenant review is finalized. | Continue or start the actual review. Explain that a sealed package and sponsor exports follow finalization. Clearly distinguish sample evidence from the user's own review. | Opening a sample, saving a draft, or entering the wizard unlocks sponsor export or is described as a sealed package. |
| CP-03 · Execution underway | A tenant review exists but current evidence does not establish readiness to finalize. | Open the same in-progress review, follow assessment progress, and inspect evidence or findings as available. Finalize and export remain upcoming. | The UI says the review is complete, sends users to a different review, or calls normal waiting a blocker. |
| CP-04 · Ready to finalize | The current review is explicitly ready to finalize and has no sealed record yet. | Take the user to that review's **Finalize** action. Keep export and sponsor handoff pending. | Readiness is shown as finalization, or export is presented as available before a sealed record exists. |
| CP-05 · Actual blocker | The review reports a specific blocker, such as required disposition or a governance hold. | State the known blocker and point to the relevant in-app resolution for this review. Do not offer an action the existing gate disallows. | A generic empty-state message hides the blocker, or the UI offers an action that bypasses the gate. |
| CP-06 · Finalized, not exported | A finalized tenant review can be identified. There is no observed successful export. | Lead with **Open Sponsor packet** for that exact review. Offer review detail as a secondary action. Show **Export** as current and sponsor readiness as upcoming. | Finalization alone implies a download, delivery, sponsor readiness, or a completed handoff. An empty dashboard, CLI, or PowerShell is the primary export route. |
| CP-07 · Export observed | An export succeeds or a trusted recorded export signal exists for this same finalized review. | Reference the in-app package the user can access and explain what is ready to share. Distinguish ready to share from sent. | A download from another review, an attempted or failed export, or a sample packet is counted as success. |
| CP-08 · State cannot be confirmed | Review status is loading, denied, or unavailable, or finalization is known but an exact review ID cannot be resolved. | During a load, wait for state rather than guessing. If no exact review can be identified, offer the scoped Reviews list or another appropriate recovery action. Preserve any confirmed facts without inventing the missing ones. | A failed or unfinished lookup is presented as a verified empty workspace, or a guessed link or export claim fills in missing evidence. |

## Walkthrough and evidence

1. Start on Home with a fresh demo or staging workspace. Exercise the no-review and sample/draft cases. Verify that the primary action starts the Authority review and that future checkpoints do not falsely warn or navigate.
2. Start a tenant-owned review and keep its ID for the walkthrough. Check the in-progress state, a genuine blocked state if a fixture supplies one, and readiness to finalize. Compare the operator Home badge and strip with the buyer-shell hint using the same review facts.
3. Finalize that review. Confirm the Home link opens its Sponsor packet. Before an export, verify that the UI does not say a packet was downloaded or sent. Export in the app and confirm the successful result from the review itself. The Home commit context does not currently prove a recorded export, so do not demand a Home export-complete badge without that evidence.
4. Exercise an unavailable status or unresolved review ID with a fixture. Record which confirmed facts and recovery routes the UI presents. Retain the case ID, surface, input state, copied label and destination, and pass/fail/not-run result. Do not substitute a screenshot of a sample or a static contract check for a live walkthrough.

## Existing coverage and follow-up

### Signed-in browser regression

The [first signed-in session suite](../../archlucid-ui/e2e/live-api-first-signed-in-session.spec.ts) exercises both product lines with the same disposable JwtBearer/BFF and SQL harness. Every scenario starts a new browser session and uploads a uniquely scoped synthetic Azure capture. The consistent capture exercises review findings, diagram and Word export in ArchLucid, and path analysis, diagram and Mermaid download in SecureNow. The partial capture retains an explicit collection warning and a conflicting storage observation. It exercises ArchLucid's real finalize/export hold and SecureNow's refusal to assert absence while still allowing a qualified diagram download. This is not proof of live identity-provider sign-in, completeness of a real Azure estate, or buyer readiness.

The focused **First signed-in session** workflow runs only these four scenarios
on changes to the suite or its CI configuration. The suite also runs last in
the existing nightly JWT lane so its captures cannot influence other tests'
latest-evidence queries. Each successful findings and diagram phase logs its
elapsed milliseconds. These are synthetic feature-branch timings, not customer
latency. Compare runs on the same runner class and capture fixture before
selecting a performance change.

From a **disposable loopback** JWT/API/SQL harness with the standard live Playwright environment and a BFF signing secret configured, start the API with `AnalysisExecution__EnableDurableSecureNowRecovery=true` and `AnalysisExecution__EnableDependencyAwareAnalysisReuse=true` as in the nightly lane. Then run:

```bash
cd archlucid-ui
LIVE_E2E_FIRST_SIGNED_IN_SESSION=1 npx playwright test live-api-first-signed-in-session.spec.ts --workers=1
```

This is separate from the component tests below. It does not change finalization conditions or require a production account.

- [Checkpoint component tests](../../archlucid-ui/src/components/CorePilotFirstReviewCheckpointStrip.test.tsx) cover upcoming checkpoints, current-step semantics, and the sponsor gate before export. [Home card tests](../../archlucid-ui/src/components/CorePilotNextStepsCard.test.tsx) cover scoped review links and the in-app packet entry.
- [New Review callout tests](../../archlucid-ui/src/app/(operator)/architecture/reviews/new/ArchitectureReviewNewSealedPackageCallout.test.tsx) cover the unsealed state and post-finalize export guidance. These tests are useful evidence for their cases, not proof that all matrix cases pass.
- Known gap in CP-08: [Home's current error branch](../../archlucid-ui/src/components/CorePilotNextStepsCard.tsx) derives the no-review state when the commit-context lookup fails. This is not a verified empty workspace. Keep the case open until the UI distinguishes those conditions.
- Scope boundary: TB-1358 defines acceptance and evidence for review. TB-1359 is the separate automated honesty gate. This contract does not change authorization, finalization, export behavior, or test enforcement.
