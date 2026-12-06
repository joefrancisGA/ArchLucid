# Cognitive walkthrough backlog

This backlog owns walkthrough coverage, friction investigations and their follow-through. It references [GTM](../go-to-market/GTM_BACKLOG.md) rather than duplicating GTM statuses, estimates, or tasks. Existing technical bugs and E2E implementation work keep their canonical engineering issue or PR. Keep references here when they support a walkthrough item.

**Status vocabulary:** Proposed · Ready · In progress · Decision needed · Deferred · Verified. Verified requires evidence at the level claimed. For example, a verified UI regression on a fixture is not a completed participant session or a beta decision. Initial rows are planning items, not findings from a completed audit.

## Active items

| ID | Priority | Work | Ready when / exit evidence | GTM relationship | Status |
| --- | --- | --- | --- | --- | --- |
| CW-001 | First | Pilot one SecureNow first-use journey from its verified entry point to a useful assessment result. Prefer the existing Free fixture; document any step it does not cover and do not claim signed-in preview coverage from it. | A real, pinned browser run with role, setup mode, known entry point, user goal, success criteria, and evidence at start, action and result. | Supports M-311 planning; can prepare G-QA-08 without satisfying it. | Ready |
| CW-002 | First | Produce a blind walkthrough review and an owner decision brief for the pilot. | Reviewer predicts action and feedback from the visible UI before seeing the script. Brief cites evidence, offers at most three owner decisions, and labels missing capture or unsupported hypotheses. | Feed the strongest unresolved predictions into M-311's uncoached human observation. | Proposed |
| CW-003 | Next | Inventory SecureNow's user-facing pages, including entry routes, role/edition visibility, important states and journey membership. | Route/role/state matrix with covered, not covered, not applicable, or not yet verified; redirects and shared shells deduplicated. No blanket claim of coverage. | Helps prioritize buyer-facing, preview and support journeys. | Proposed |
| CW-004 | Next | Compare consistency and point-of-need help across shared surfaces. | Compare visible terms, next actions, outcome states and recovery links. Group shared causes into single findings; preserve legitimate differences. | Prepares M-315; does not replace the owner stuck-state check. | Proposed |
| CW-005 | Next | Close the loop on the first accepted design change. | [UI fix and deterministic assertions](https://github.com/joefrancisGA/ArchLucid/pull/9707), [pinned Chromium replay](https://github.com/joefrancisGA/ArchLucid/actions/runs/47604611989/job/145940280037), and [revised captures](https://github.com/joefrancisGA/ArchLucid/actions/runs/47604611989/artifacts/15975214130). | Keep the uncoached teach-back under M-311; synthetic browser proof does not close a GTM validation item. | Verified (synthetic only) |
| CW-006 | After pilot | Decide which journeys to add and how often to run them. | Compare human review minutes, accepted findings, duplicates and the rerun evidence. Prioritize changed/high-impact journeys first; propose wider inventory sweeps only if they pay for themselves. | GTM sets priorities by buyer and launch impact, not by number of automated observations. | Proposed |

## Intake and closure

CW-005 replay source: `ce8373c1ad9d67ce076fc41e56216490824d0d88`. The hosted replay passed three diagram-enabled Chromium cases and one diagram-disabled case. The revised UI distinguishes the recorded public IP count, inventory gaps, and untested live reachability, with separate assertions for the limits of the deny-rule evidence and for the diagram. This is not evidence of live access, observed reachability, or participant comprehension. For the pending uncoached follow-up, show the revised first viewport before any explanation and ask: “What did SecureNow establish about this public IP, and how can you tell?”

Create a finding only when there is a visible ambiguity, an unnecessary step, a material state gap, or a useful cross-page comparison. Record the journey and role, revision and evidence link, affected task, observable cue (or missing cue), predicted consequence, and whether it was observed with a human or is an AI hypothesis. Mark unsupported cases as gaps. Reuse existing identifiers for the same underlying issue.

An accepted issue becomes one product decision, engineering fix, E2E evidence task, or human validation action. Link to the primary record and list the next action here. Close with a pinned repeat run or an explicit decision to defer or decline. Never close a GTM human or release item based on fixture evidence alone.
