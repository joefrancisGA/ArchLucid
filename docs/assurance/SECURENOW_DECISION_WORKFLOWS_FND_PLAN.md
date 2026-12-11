> **Scope:** Three read-only SecureNow workflow proposals for authorized Azure evidence. Reuse existing evaluators and authorization boundaries. No automatic remediation, production scheduling, or new approval authority.

# SecureNow decision-to-verification workflows

Start with **FND-224** for one proposed public-ingress change. **FND-225** and **FND-226** can be developed independently. Use the existing report and review surfaces where they fit. These items do not add a scanner, an alternate evidence store, or competing graph semantics.

## FND-224 — Show a pre-change security consequence card

**Augments** the existing [systemic remediation and bounded counterfactual work](FND142_145_ENGINEERING_CLOSEOUT.md), [operational what-if and second-order workbench advisory](FND146_FND150_ENGINEERING_CLOSEOUT.md), and FND-223. Keep the existing signed review and server decision boundaries. This is a projection on the workbench, not a new planner, advisory gate, or executor.

- Bind the card to one authorized baseline snapshot, exact plan/action revision and evaluated scope. Render modeled exposure removed, residual or newly introduced modeled exposures, affected approved dependencies where evidence exists, and material unknowns. Keep predicted risk reduction distinct from potential service disruption. Show why each consequence follows, with evidence references and the needed post-change verification.
- A changed plan, outdated baseline, unsupported dependency or incomplete model must not inherit an earlier result or appear safe. Preserve applicable blocking verdicts from the existing gate. The card alone cannot authorize approval or execution.
- When the later [FND-008 runtime result in #10615](https://github.com/joefrancisGA/ArchLucid/issues/10615) is available for the matching action and scope, present forecast and verified outcome separately. A forecast must not be retroactively rewritten to match the outcome. Until that result exists, use an explicit not-yet-verified state.

**Acceptance.** For one scoped proposal, show path A modeled removed, path B still present, and an approved dependency whose effect is unknown. Replacing the plan invalidates the previous forecast. A later authorized observation that contradicts the forecast is visible as a discrepancy and does not close the finding based on the preview. Tests cover the existing workbench consumption boundary, including a foreign-scope receipt and stale plan revision.

## FND-225 — Present an evidence-linked case for combined risk

**Augments** [FND-006 finding identity](FND006_ENGINEERING_CLOSEOUT.md), [FND-142/FND-143 causal and portfolio work](FND142_145_ENGINEERING_CLOSEOUT.md), and the FND-218 narrative when available. Start with one supported combination, such as modeled internet-origin exposure and a separately evidenced sensitive-data dependency. Use an existing finding review or path inspector view with a read-only case projection, not a new case-management system.

- Require evidence for the relationship between member findings. Co-location or equal severity is not evidence of a common cause. Show the connecting facts and any incomplete links, affected assets, the suggested first action and its evidence-based closure test.
- Keep original finding IDs, severity and disposition intact. Counting cases must not inflate or replace counts of unique findings. Closing one member, accepting risk, or verifying one change does not resolve the combined risk. Derive the case indication from current supported evidence and show unresolved members. Only show an owner where an authorized existing source provides one.

**Acceptance.** Related findings appear together with a traceable reason and a viable first action. Similar findings without the connecting evidence are not grouped as a confirmed case. Partial evidence, a resolved member, or a cross-scope relationship cannot silently create or resolve a combined-risk case.

## FND-226 — Save a scoped question as a repeatable evidence check

**Augments** [authorized SecureNow evidence access](../architecture/FND061_INFRA_EVIDENCE_ASK.md), [FND-126 baseline comparison](FND126_POSTURE_BASELINE_COMPARABILITY.md), and FND-221. Start with one typed template, for example “Which assets gained modeled public ingress since the accepted baseline?” A policy-qualified variant may say “without an approved exception” only when the exact reviewed exception state is available. Do not assume that an absent exception record means no exception exists.

- Save the template ID and version, typed parameters, subscribed scope and baseline selection policy. On a manual rerun, resolve and authorize the pinned baseline and comparison capture anew, recheck evidence access, and record the exact evidence and evaluator versions used. Return matched assets, known absence only within the assessed scope, and explicit not-assessed or inconclusive cases. Keep earlier run results read-only.
- No arbitrary SQL, KQL or executable prompt. Optional natural language labels may help users find the check but cannot change its predicate or produce its verdict. No scheduled execution, autonomous collection, alert dispatch or Azure writes in this slice.

**Acceptance.** Re-running the same version against the same eligible inputs reproduces the same result and citations. A newer capture on comparable inputs identifies a supported change. Lost visibility yields unknown, and revoked access or a cross-subscription input cannot return partial foreign results. A change to the template version or parameters is identifiable as a different check, not a silent rewrite of history.

Use focused behavior and evidence-scope tests. No full master CI or live customer mutation.
