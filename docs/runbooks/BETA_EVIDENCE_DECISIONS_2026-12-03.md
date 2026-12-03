# December 3, 2026 beta evidence and decisions

Pinned working-tree reference: `41156476579a533f2907d29ddf73f12210050f8f`. This is a triage snapshot, **not a selected release candidate or a go decision**. Evidence at another revision is for comparison only. Do not trigger deployment or reprice tiers from this note.

| Decision | Verified | Still needed |
| --- | --- | --- |
| Select a beta candidate | FND-106 and the bounded FND-166 closeouts are merged ([#9057](https://github.com/joefrancisGA/ArchLucid/pull/9057), [#9053](https://github.com/joefrancisGA/ArchLucid/pull/9053)). | Candidate selection and approval are tracked under [GTM preview and beta decisions](../go-to-market/GTM_BACKLOG.md#gtm-preview-and-beta-decisions). This runbook supplies evidence only. |
| Roll out Historical Impact migration 447 | RC52 port is merged ([#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059)). Both [disposable SQL cases](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142636853/artifacts/15747203916) passed, covering a fresh journal and a retained legacy-443 journal. | Collect the [read-only journal check](../assurance/FND107_HISTORICAL_IMPACT_INDEX.md#compare-deployed-dbup-journal-identities-before-rollout) from each authorized routed tenant catalog. Neither rehearsal establishes the deployed 443/447 state. |
| Offer the SecureNow Free preview | Client-only Chromium and the [standalone mock operator shell](https://github.com/joefrancisGA/ArchLucid/actions/runs/47153113010/job/144419708785) passed synthetic checks. No customer environment was exercised. | The signed-in G-QA-08 walkthrough and buyer-facing decision are tracked under [GTM preview and beta decisions](../go-to-market/GTM_BACKLOG.md#gtm-preview-and-beta-decisions). |
| Resolve Authority recovery and target design | The paired inventory case passed hosted SQL. Both [focused probes](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142143631) failed on different boundaries. | Investigate the clean-seal failure and the missing target design separately, as detailed below. No baseline change. |
| Close TB-2028 first-load performance | The scoped post-fix production build measured `/welcome` at 1,722.0 kB against the unchanged 1,804.6 kB ceiling. | Confirm module-level chunk ownership and repeat on the selected candidate. The separate `/` route failed the overall budget check on this build. |
| Resolve TB-1166 pricing | GTM [M-200](../go-to-market/GTM_BACKLOG.md) records the owner decision still required on Team versus Professional economics. | Owner chooses included value, tier boundaries and pricing. Implementation, quote/checkout verification and any release decision remain separate. |

## Focused Authority readout

The [two-case receipt](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142143631/artifacts/15747014601) used `23c5a5c7`. Release compilation succeeded. Two cases failed, with no passes or skips.

- **Restart parity (`restart-clean-seal`).** The clean request was admitted but did not pass the clean-seal helper. The test had not yet armed the interruption barrier or restarted the worker. This marker spans terminal outbox disposition, manifest existence and finalize readback, so it does not identify the failing assertion or establish a checkpoint reuse defect. Trace those clean-seal boundaries first.
- **Golden target design (`design-neither-platform`).** The original `gc-001` brief was admitted and its seal verified without an Azure extractor pin. The committed target manifest selected neither App Service/Container Apps nor Azure SQL. This is a missing proposed design in this synthetic case, not a result about discovered resources. Compare admitted capabilities, the topology proposal and the canonical manifest projection to find the first missing step. The passing paired-inventory case is complementary, not a substitute.

Neither result changes the locked Golden artifacts or justifies re-locking them.

## TB-2028 production-build reading

[RC52 build artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/47018081354/artifacts/15696034894), checkout `43b244877d75c910543a20aedddd6e784cfb21e2`: `/welcome` was **1,825,119 uncompressed first-load JS bytes** (1,782.3 kB on the repo's byte/1024 metric, 29 chunks), below the 1,804.6 kB ceiling (1,779.6 + 25.0). This is production build output, not live deployed network traffic. The relevant layouts and marketing-strip blobs differ from the later [TB-2028 fix](https://github.com/joefrancisGA/ArchLucid/pull/9005). The later [master artifact checked](https://github.com/joefrancisGA/ArchLucid/actions/runs/47062470214/artifacts/15702066384) contains the baseline only, not route statistics. Fetch `.next/diagnostics/route-bundle-stats.json` on the selected post-fix build and use the unchanged `check:first-load-js` validator. Do not substitute compressed transfer size or the historical measurement.

The [post-fix production bundle artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/47153113010/artifacts/15753649883) was built from `fb28a9ebf18b215b3a51fbda333942361f76305d`, which includes the `/welcome` import fix. The route used **1,763,315 uncompressed first-load JS bytes** (1,722.0 kB on the repo metric, 28 chunks), 82.6 kB below the unchanged **1,804.6 kB** ceiling. The route evidence says `WITHIN_BUDGET`. This is a build measurement, not live traffic or proof for a selected beta candidate.

The unchanged `check:first-load-js` command failed overall because `/` was 2,774.8 kB versus its 2,771.6 kB ceiling, an overage of 3.2 kB. No other tracked route was over budget, and no tracked route was missing. The artifact lists chunk paths, but does not establish module-level exclusion of the operator shell from `/welcome`; retain that evidence requirement and leave TB-2028 open.

## Runner trigger screen

The [December 3 runner-usage artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/47127851420/artifacts/15739143851) covers 12:00:00Z–13:59:59Z. Joined all 413 manifest runs to workflow, event and head SHA; all recorded job manifests were complete. Observed runner elapsed time was 723.58 minutes, excluding queue time and unfinished duration. This is utilization, not a bill. No same-workflow/same-head pair crossed event types in this sample; that check does not prove there is no cross-workflow redundancy. No trigger was removed. Require the exact two producers, matching candidate/input scope and unchanged required-check behavior before replacing either trigger.
