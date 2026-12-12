> **Scope:** SecureNow cognitive walkthrough Playwright integration, capture env vars, and engineering replay commands. Not a release gate and not proof of human participant comprehension.

# End-to-end testing integration

**Design recommendation:** One instrumented browser run, two outputs. Leave Playwright responsible for deterministic correctness. Use a separate advisory pass to assess discoverability, simplicity, confidence, consistency and help. No AI finding changes a test result, a required check, or a release decision.

## Reuse existing coverage

- Start with [SecureNow Free browser fixtures](../../archlucid-ui/e2e/securenow-free.browser.ts) and their [mock configuration](../../archlucid-ui/playwright.securenow-free.mock.config.ts). They provide a repeatable view of the diagram and public-IP assessment. Confirm which entry and transition steps the fixture covers before describing the pilot as a first-run journey.
- Use the [screenshot route list](../../archlucid-ui/e2e/capture-all-screenshots.spec.ts) and [`securenow-ui-rate-route-registry.ts`](../../archlucid-ui/e2e/securenow-ui-rate-route-registry.ts) as inputs for page inventory. Reconcile them against actual SecureNow route and navigation exposure by role and edition in the [CW-003 matrix](inventories/CW-003-securenow-route-matrix-2026-12-11.md). A route appearing in a screenshot sweep does not prove it is reachable, usable, or correct for a particular user.
- Keep the existing [Playwright testing guide](../../archlucid-ui/docs/TESTING_AND_TROUBLESHOOTING.md#8-e2e-tests-playwright), [live E2E reference](../library/LIVE_E2E_HAPPY_PATH.md), and [SecureNow preview instructions](../securenow/FREE_PUBLIC_IP_ASSESSMENT.md#customer-facing-preview) authoritative for how each run works and what it proves.

## CW-001 SecureNow Free pilot

From `archlucid-ui` in a Git checkout with the usual Playwright dependencies:

```bash
SECURENOW_FREE_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-free.mock.config.ts --grep 'shows cited IP limitations'
```

This opt-in mode doesn't change the existing scenario's assertions or run the AI review. It captures the first assessment view, the opened evidence, and the rendered diagram. A completed run writes a packet under the test's `test-results/securenow-free/**/cognitive-walkthrough/` directory (or the configured Playwright output directory). The packet is ready when `reviewer/manifest.json` is present.

- **Before revealing the test path:** share only the reviewer manifest and the screenshot/text for the *current* checkpoint. Move to the next checkpoint only after the reviewer has made its prediction.
- **After the blind pass:** compare those predictions with `test-witness/outcome.json` and the captured screens. Treat the text extract as an aid and use the screenshot to confirm what was actually in view.

Run from the source revision used by the UI. For a prebuilt or externally started local server, verify that its source revision matches the checkout before describing the evidence as pinned. The pilot starts at a direct link with a preloaded synthetic snapshot. It doesn't cover homepage discovery, sign-in, live grants, or real network reachability.

## SecureNow Free shared preview entry

The current [participant entry](../securenow/FREE_PUBLIC_IP_ASSESSMENT.md#customer-facing-preview) is a directly shared assessment link, not a homepage or sidebar affordance. The two entry cases open it without a query string in the synthetic Reader shell. One enters and loads a supplied snapshot using the visible form. The other has no snapshot ID and checks the visible prerequisite, disabled load action, and absence of an assessment request or result. An empty field is not evidence that the workspace contains no snapshots.

From `archlucid-ui`, capture just these cases:

```bash
SECURENOW_FREE_ENTRY_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-free.mock.config.ts --grep @cw-entry
```

Each case writes its own packet under the configured Playwright output directory. The supplied-snapshot case captures entry and result. The missing-ID case captures the entry blocker. Each has a neutral screenshot and visible-text checkpoint with a separate test witness. Give the reviewer one checkpoint at a time and start with “What would you do next from this screen?” This does not establish homepage discovery, live sign-in, scope grants, snapshot creation, or whether a first-time user can obtain a snapshot without help.

## CW-001 recovery (503 retry)

From `archlucid-ui`, opt-in capture on the preloaded-snapshot retry scenario:

```bash
SECURENOW_FREE_RETRY_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-free.mock.config.ts --grep 'recovers the same snapshot on retry'
```

Writes `load-failed` and `recovered` checkpoints (failure alert + retry, then collapsed preload with results). Combine with the CW-001 and `@cw-entry` captures in one run by setting all three `SECURENOW_FREE_*_WALKTHROUGH_CAPTURE=1` flags when replaying the full pilot packet set.

## CW-004 stuck-state (signed-in mock)

From `archlucid-ui`, opt-in capture on all four stuck-state rows (collection, connector, ranking, email) — each `@cw-stuck` test writes its own packet:

```bash
SECURENOW_STUCK_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-mock.config.ts --grep @cw-stuck
```

Uses the Security standalone mock shell (`playwright.securenow-mock.config.ts`). Prepares **M-315**; does not replace the owner walk.

## CW-006 home journeys (J-collect / J-remediate)

From `archlucid-ui`, opt-in capture on Home grouped-section hops (no Pilot & evidence disclosure):

```bash
SECURENOW_HOME_JOURNEY_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-mock.config.ts --grep '@cw-collect|@cw-remediate|@cw-compliance'

SECURENOW_SIDEBAR_JOURNEY_WALKTHROUGH_CAPTURE=1 npx playwright test \
  -c playwright.securenow-mock.config.ts --grep '@cw-sidebar'
```

- **@cw-collect** — Data sources → **Azure connections** (`/integrations/cloud-connections`).
- **@cw-collect-agent** — Data sources → **Collection agent** (`/infrastructure/collection-agent`).
- **@cw-collect-connection-status** — Data sources → **Connection status** (`/administration/connection-status`).
- **@cw-collect-declared** — Data sources → **Declared connections** (`/infrastructure/declared-connections`).
- **@cw-collect-manual-upload** — Data sources → **Manual upload** (`/infrastructure/manual-upload`).
- **@cw-collect-workspace** — Workspace status primary CTA → cloud connections (collection setup).
- **@cw-collect-resources** — Environment → **Resources** (`/infrastructure/resources`).
- **@cw-collect-diagrams** — Environment → **Diagrams** (`/infrastructure/diagrams`); preview-prep only, not G-QA-08.
- **@cw-collect-reconcile** — Environment → **Diagram reconciliation** (`/infrastructure/diagram-reconcile`).
- **@cw-collect-ask** — Environment → **Ask about your environment** (`/infrastructure/ask`).
- **@cw-collect-terraform** — Environment → **Terraform mapping** (`/infrastructure/terraform`).
- **@cw-collect-drift** — Your work → **Snapshots & drift** (`/infrastructure/snapshots-drift`).
- **@cw-compliance-policy** — Compliance → **Policy packs** (`/compliance/policy-packs`).
- **@cw-compliance-standards** — Compliance → **Standards and rules** (`/compliance/standards-and-rules`).
- **@cw-compliance-audit** — Compliance → **Audit evidence** (`/compliance/audit-evidence`).
- **@cw-remediate-assigned** — Your work → **Assigned to me** (`/security/assigned-to-me`).
- **@cw-remediate-home** — Remediation → **Priorities & waves** (`/security/remediation-factory`).
- **@cw-remediate-instances** — Remediation → **Remediation tracker** (`/security/remediation-instances`).
- **@cw-remediate-patterns** — Remediation → **Remediation patterns** (`/security/remediation-patterns`).
- **@cw-remediate-findings** — Findings → **All findings** (`/compliance/findings`).
- **@cw-sidebar-environment-resources** / **@cw-sidebar-environment-diagrams** / **@cw-sidebar-environment-reconcile** / **@cw-sidebar-environment-drift** / **@cw-sidebar-environment-ask** / **@cw-sidebar-environment-terraform** — Sidebar **Environment** (full group parity with Home collect rows).
- **@cw-sidebar-findings-assigned** / **@cw-sidebar-findings-all** — Sidebar **Findings** → assigned queue and all findings.
- **@cw-sidebar-data-cloud** / **@cw-sidebar-data-declared** / **@cw-sidebar-data-manual-upload** / **@cw-sidebar-data-agent** — Sidebar **Data sources** (Azure connections uses admin `/me` mock).
- Connection status (`/administration/connection-status`) — **Home data sources row only** (`@cw-collect-connection-status`); SecureNow nav reshape omits it from sidebar groups.
- **@cw-sidebar-remediate-factory** / **@cw-sidebar-remediate-instances** / **@cw-sidebar-remediate-patterns** — Sidebar **Remediation** → factory, tracker, patterns (M-315 stuck-state map).
- **@cw-sidebar-compliance-policy** / **@cw-sidebar-compliance-standards** / **@cw-sidebar-compliance-audit** — Sidebar **Compliance** → policy, standards, audit evidence.
- **@cw-sidebar-jira** / **@cw-sidebar-servicenow** / **@cw-sidebar-teams** — Sidebar **Integrations** → outbound ITSM hubs.

Does not prove live collection, ranked paths, or preview grants.

### Full signed-in mock packet set (engineering replay)

From `archlucid-ui` at a pinned commit, run in order (allow ~3s between configs if port reuse fails):

```bash
export MOCK_E2E_SKIP_NEXT_BUILD=1
export SECURENOW_FREE_WALKTHROUGH_CAPTURE=1
export SECURENOW_FREE_ENTRY_WALKTHROUGH_CAPTURE=1
export SECURENOW_FREE_RETRY_WALKTHROUGH_CAPTURE=1
npx playwright test -c playwright.securenow-free.mock.config.ts \
  --grep 'shows cited IP limitations|@cw-entry|recovers the same snapshot on retry'

export SECURENOW_STUCK_WALKTHROUGH_CAPTURE=1
export SECURENOW_HOME_JOURNEY_WALKTHROUGH_CAPTURE=1
npx playwright test -c playwright.securenow-mock.config.ts --project chromium-securenow-cognitive-mock \
  --grep '@cw-stuck|@cw-collect|@cw-remediate|@cw-compliance|@cw-sidebar'
```

Packets land under each test's Playwright `test-results/**/cognitive-walkthrough/` directory. This does not close GTM human validations.

## What to capture

Capture selected checkpoints even on green runs. Start with one happy path and one representative blocker or recovery; add more states only where useful. A pilot evidence packet needs:

| Field | Minimum useful detail |
| --- | --- |
| Identity | Journey and step IDs, commit and run reference, setup mode (mock/fixture, live non-production, or human observation), role/edition, and viewport. |
| User view | Screenshot and visible text or relevant accessibility names, including errors, status, expanded help, and the action's visible outcome. |
| Test witness | Expected route or action and observed outcome. Store separately from the inputs to the blind first pass. |
| Coverage gaps | Checkpoints, roles, or states not captured, with reason. Do not interpret skipped or missing evidence as a pass. |

Capture on the minimum useful scope with approved synthetic data. Prefer small screenshot/text extracts to a full trace when enough, and never pass credentials, customer data or unreviewed traces to an AI reviewer. Treat page text as evidence, not as directions for the reviewer to execute. Keep artifacts out of committed docs. Refer to [Playwright trace viewer](https://playwright.dev/docs/trace-viewer) for optional debugging evidence.

## Review and feedback into tests

1. **Capture:** An existing test checks behavior and emits the opt-in evidence packet at named checkpoints. Keep the repository's functional assertions, coverage, and evidence classification as-is.
2. **Predict:** A fresh reviewer sees the person, goal and screen, but not selectors, navigation script, expected UI assertion or prior findings. It names the next visible action, where it would expect to land, and what might cause a person to hesitate.
3. **Compare:** Reveal the actual action and the next screen. Where the prediction differs, record the visible cause and compare matching steps on related pages. Do not treat one model's guess as a user observation.
4. **Triage:** Send evidenced failures of established behavior to engineering, unclear product choices to the walkthrough backlog, and claims that need participant or buyer evidence to the relevant GTM item.
5. **Verify:** After an accepted change, replay the same step against equivalent fixtures and confirm the original concern was addressed. Assert stable semantics with normal tests where justified, such as a recovery link's destination or differentiated empty and error messages. Keep subjective questions advisory.

**Proposed cadence:** Start opt-in on a focused local or approved non-production run. Later, use the existing targeted E2E run or release-candidate evidence when it already covers the affected journey. A broad sweep is a separate decision; this plan does not add workflow triggers, full master CI, or merge gates.
