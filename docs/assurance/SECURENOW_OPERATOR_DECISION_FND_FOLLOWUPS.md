> **Scope:** Internal, read-only SecureNow proposals for one authorized Azure subscription. Reuse existing engines, verdicts, reports and owner tracks. No automatic collection, remediation, scheduling or change to release gates.

# SecureNow operator decision follow-ups

Start with **FND-221** on the existing Infrastructure Overview preview. Add the detailed evidence-gap view through **FND-222**, and the weekly action comparison through **FND-223**. When the FND-218–FND-220 posture-narrative work is available, surface the same pinned results there without making it a prerequisite for the preview. The narrative and thesis must not recalculate or strengthen source conclusions.

## FND-221 — Explain what changed risk versus visibility

**Augments** the delivered [FND-126 posture preview and comparability contract](FND126_POSTURE_BASELINE_COMPARABILITY.md). Keep [FND-126 engineering](FND126_ENGINEERING_CLOSEOUT.md) closed and G-ASSURANCE-38 unchanged. Start with two sealed observations for the same monitored subscription boundary and one modeled public load-balancer ingress pattern.

- On the existing preview, report changes on continuing assets separately from assets entering or leaving the monitored inventory. Distinguish supported added/removed modeled exposure, changed coverage, incomparable projection or scope, and unresolved changes. The latest incomplete observation remains visible. Never skip it to manufacture a favorable comparison.
- Attribute an observed property difference to a modeled exposure delta only when the scoped evidence and recomputation support that explanation for the reviewed case. Otherwise show what changed and say cause is unresolved. Retain both capture references, observation times, the relevant property/edge change and the before/after exposure evidence. Distinguish modeled paths from live connection evidence. Never subtract a disappeared finding when the corresponding later inputs were not collected.
- Show a brief plain-language explanation, linked evidence, and the material limitation or next action. Reuse canonical scenario/asset identity so multiple paths don't get counted as multiple newly exposed assets. No new score, baseline adoption, or collection service.

**Acceptance.** One pair shows a newly modeled ingress exposure with its supported change, one loses permission or coverage and produces no improvement claim, and one verifiably removes the exposure within stated scope. Include zero net delta with one addition and one removal, incomparable projection and wrong-subscription controls. Verify these through the existing scoped preview boundary and a short reporting formatter.

## FND-222 — Show material evidence gaps beside each affected verdict

**Augments** [FND-102 collection coverage and analytical receipts](FND102_INVENTORY_RECONCILIATION.md) and [FND-132 bounded recollection](FND132_BOUNDED_TEMPORAL_RECOLLECTION.md). Start with the same ingress scope. Keep those closeouts and G-ASSURANCE-44 intact.

- Project existing permission, partial/truncated collection, stale observation, and unsupported resource/claim states into a short verdict-level panel. Show the affected claim and asset scope, missing evidence, collection time and reason where known, and a scoped read-only next step. Make the same limitations available to the FND-221 preview and narrative consumer. This can start independently of FND-221, with reuse of its coverage semantics.
- Distinguish not collected, not applicable, and assessed with no applicable path. If resource membership or a denominator is itself unknown, report unknown rather than guessing a count or ratio. Show the smallest evidence refresh that could settle the verdict, but do not request new privileges or initiate a refresh from this slice. Never disclose evidence across resource or subscription authorization boundaries.

**Acceptance.** Two fixtures with the same visible path list yield different presentations when one capture is complete and the other is denied or truncated. The incomplete result does not claim absence, and the guidance names the missing input rather than saying only “run another scan.” Unsupported is not presented as a failure or a clear result.

## FND-223 — Show a feasible weekly remediation shortlist

**Augments** the [FND-089 advisory portfolio optimizer](FND089_REMEDIATION_PORTFOLIO_OPTIMIZER.md), [FND-090 offline impact evaluation](FND090_OFFLINE_PORTFOLIO_IMPACT.md), [reviewed portfolio work](FND142_145_ENGINEERING_CLOSEOUT.md) and the [second-order planning work](FND146_FND150_ENGINEERING_CLOSEOUT.md). First slice uses a small, pinned, operator-reviewed action set, supplied team-minutes and disruption budgets, and one existing change window. Keep representative optimizer benchmarking under G-ASSURANCE-10.

- Produce a read-only choice between the feasible advisory bundle and a severity-ordered baseline under the same constraints. Show prerequisites, conflicting or deferred actions, the reviewed paths or scenarios each option is expected to affect, the cost or disruption assumptions, modeled residual exposure and verification steps. Distinguish optimizer coverage points, separately modeled impact, and observed post-change risk. Do not call them interchangeable.
- Do not infer staffing, timing eligibility, or service safety. Apply existing window and prerequisite checks when their inputs are supplied. Surface missing estimates, inability to establish fit, safety questions and solver limits explicitly. No automated schedule, ticket creation, approval or plan execution.

**Acceptance.** A reviewed fixture shows a feasible shared-control action that protects more of the stated scope than spending the same budget on top-severity tickets. A cheap-looking option with a maintenance or dependency conflict cannot appear ready. A bounded, stale or incomplete result cannot claim optimality, measured risk reduction or deployment authority.

## Augment the existing FND-008 runtime item, not its schema

The implementation remains [open issue #10615](https://github.com/joefrancisGA/ArchLucid/issues/10615). Add this reporting acceptance criterion when wiring its output into posture reporting: after path A is removed and path B remains, the report says **change verified, exposure remains**, cites B on the later scoped snapshot, and never counts the asset as remediated. If the residual check is inconclusive, display **change verified, exposure unknown** only when the change itself was verified. If the residual outcome is unavailable, show that limitation without inferring closure from a path hash disappearing. Carry through unaffected existing finding dispositions and audit history.

Verify scoped preview behavior and focused fixture/receipt cases only. Do not run full master CI for these slices.
