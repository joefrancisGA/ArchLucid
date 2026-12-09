# Release blockers and evidence gaps

Snapshot dated **2026-12-09**. Evidence applies to the cited runs and revisions only. This list does not change [CI gate policy](CI_RELEASE_GATE.md), rollout settings, or GTM priorities. It replaces the 2026-12-02 queue note. [Arc run 46945825266](https://github.com/joefrancisGA/ArchLucid/actions/runs/46945825266) finished on 2026-12-02 at 4:01 PM ET with conclusion **failure**. Do not dispatch another copy of that SHA.

## Still an engineering signal

| Item | What was measured | What remains |
| --- | --- | --- |
| Golden Cohort JSON contract | [Nightly 47999861944](https://github.com/joefrancisGA/ArchLucid/actions/runs/47999861944) on master `5f24222f2b09` (**2026-12-08, 1:09 AM ET**) passed `cohort-contract`. The 2026-12-02 compile stop is closed. | Keep this result separate from simulator drift and the authority brief. |
| Simulator drift vs the locked cohort | Same nightly, [cohort-simulator-drift](https://github.com/joefrancisGA/ArchLucid/actions/runs/47999861944/job/147323044916): **20/20 SHA mismatch** and **20/20 category unavailable**. `gc-001` actual `79C97BD2C99D98645437F025C60CB399808B6AD8586599C914806A8F5DBD42B4` matches the December Authority capture in [the 2026-12-01 attribution](../quality/golden-cohort-gc001-2026-12-01.md). Categories are unavailable because the sealed Authority path does not rerun legacy Compliance/Cost/Critic/Topology agents. | Do **not** re-lock `tests/golden-cohort/cohort.json` to silence the nightly. A re-lock needs the [owner ritual](../library/GOLDEN_COHORT_RELOCK_VS_RUBBER_STAMP_CONTRACT.md). `python3 scripts/assurance/verify_december_golden_cohort_attribution.py` checks the recorded bytes only. |
| Authority Golden brief | Same nightly, [cohort-authority-contract](https://github.com/joefrancisGA/ArchLucid/actions/runs/47999861944/job/147323044981): four inventory cases passed. `Golden_brief_commits_requested_target_platforms_without_observed_inventory` failed with stages `design-no-persisted-topology-result` and `design-requirements-retained-no-target-topology`. The factory capabilities were on the knowledge model and no target component was published, so the commit had neither an app platform nor Azure SQL. | The model draft stays opt-in. When that draft is ineligible, a Golden Azure review that already carries `App Service or Container Apps` and `Azure SQL` now projects those two names as unverified target components (`NotYetEvaluated`, not observed inventory). A hosted nightly after this change is still required before calling the job green. Today's nightly [48241723451](https://github.com/joefrancisGA/ArchLucid/actions/runs/48241723451) was still in progress on `fc3b6df5d2dd` when this snapshot was written (**2026-12-09, 1:11 AM ET** start). |

`golden-cohort-nightly` on `master` failed every completed run from 2026-12-02 through 2026-12-08. The contract job is not the failing job.

## Closed on the cited evidence (do not reopen as FND work)

| Item | Pin | Remainder, if any |
| --- | --- | --- |
| Disposable SQL timeout diagnosis | [Phase-marked job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46945825266/job/143693708394) on run 46945825266 **succeeded**. The older unmarked exit 124 is not the current verdict. | None for that rehearsal. |
| FND-084 runtime shadow and Authority lease SQL | [Shadow and lease job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46945825266/job/143693708165) **succeeded** (lease regression, adjacent lineage, observer and publication). Engineering row is closed. | Deployed shadow and any enforcement decision stay **[G-OPS-19](../go-to-market/GTM_BACKLOG.md)**. |
| FND-073 production telemetry | Instrumentation and the offline replay are recorded. The active row was transferred on 2026-12-02. | **[G-ASSURANCE-16](../go-to-market/GTM_BACKLOG.md)**. An empty or enforcement-off window is not a live quarantine result. |
| FND-081 isolated shadow | Tooling closed 2026-12-02. Synthetic checks are not staging qualification. | **[G-ASSURANCE-07](../go-to-market/GTM_BACKLOG.md)** for an approved pass/rollback and a confirmed critical block. |
| FND-086 changed capture | Engineering closed 2026-12-07. The Arc Worker step on 46945825266 never ran because the API Release build failed. | Pilot enablement is **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)**. See [FND-086 closeout](../assurance/FND086_ENGINEERING_CLOSEOUT.md). |
| FND-180 report boundary | Engineering contract and regressions closed ([FND180 closeout](../assurance/FND180_ENGINEERING_CLOSEOUT.md)). Arc step **Verify the FND-180 report provenance boundary** was **skipped** on 46945825266 after the API Release build failed; a skip is not a pass. | Retain green Arc TRX on the selected candidate under **G-OPS-30**. Human reviewer identity stays **G-ASSURANCE-06**; independent-model production stays **G-ASSURANCE-47**. |
| Golden Cohort admission | Guided `gc-001` ownership passed 1/1 with zero skips on the cited December job. | Keep it separate from drift and fresh exports. |
| Runner usage | Operational follow-up, not a release gate. The 2026-12-02 queue delay was shared across workflows and was not isolated to Arc. | None in this ledger. |

The Arc job **SCIM compile, Golden exports, and Worker reuse** failed at **Build exact PR API test project in Release** on `6790acbd`. Fresh Golden exports, FND-076/086 Worker cases, and simulator drift in that run were skipped. Later nightlies are the verdict for the contract and the drift, not a replay of that build.

## Owner execution (not a coding batch)

| Item | Tracking | Close when |
| --- | --- | --- |
| SecureNow Worker restart | **[G-OPS-02](../go-to-market/GTM_BACKLOG.md)** | Record the isolated real-worker rehearsal. Repository CI is not that record. |
| Authority Worker restart | Still open as an operations proof. The 2026-12-02 actual-Worker attempt stopped while installing the partial fixture. [PR #8890](https://github.com/joefrancisGA/ArchLucid/pull/8890) corrected the status representations. | Prove scoped rollback, the required failure remaining unsealed, and exactly-once publication on a corrected revision. Do not use run 46900067022 as that verdict. **G-OPS-02** is the SecureNow rehearsal, not this Authority proof. |
| Buyer smoke and FND-083 deployed observation | **[G-OPS-11](../go-to-market/GTM_BACKLOG.md)** | Name the non-production target, then run the [staging runbook](ISOLATED_STAGING_BUYER_FND083.md). The disposable SQL rehearsal is not a deployed API/Worker pair. |
| FND-075/076 pilot flags | **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)** | Owner enablement on an isolated pilot. Do not flip production flags from this ledger. |

Adjacent and separate: [issue 9020](https://github.com/joefrancisGA/ArchLucid/issues/9020) stays open until an authorized catalog's DbUp journal is read. Source numbering alignment is not that journal.
