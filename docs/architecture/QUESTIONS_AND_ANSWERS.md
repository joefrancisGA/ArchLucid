# ArchLucid / SecureNow — Architecture Questions and Answers

Living architectural examination and decision-development record. Initial compilation: 2026-11-25.

## Maintenance contract

For every completed ArchLucid / SecureNow architecture examination question, append a uniquely numbered entry to this document before moving on to the next examination question. Record the question, owner's answer (verbatim when available), assessment and level transition, architectural refinements, governing invariant, and related backlog IDs/PRs or explicitly outstanding work. Include unanswered or missed questions and the corrective lecture. Repeated prompts are not new entries. Preserve prior entries; do not silently rewrite the owner's answers. Clearly distinguish proposed design, verified implementation evidence, and backlog-only work. Record newly authorized backlog updates as follow-up annotations. Use the current repository revision and existing open documentation PR where appropriate; preserve the owner's merge authority. This is a documentation workflow, not authorization to implement or execute customer changes.

The questions and answers in the main log are taken from the available conversation; formatting and punctuation may be normalized. The earlier-topic appendix is reconstructed from summarized context, not an exact transcript. Scores are examination assessments, not product assurance or code-verification results.

## Completed examination log

### AQ-001 — Unsupported Azure resource types and analytical coverage

**Question (level 7):** Suppose Microsoft introduces a new Azure resource type with security characteristics that none of SecureNow's existing analytical engines understand. The resource is successfully discovered during inventory collection, but the security engines silently ignore it because they lack the necessary analytical capabilities. Consequently, the customer receives an apparently favorable security assessment despite a significant gap in coverage. How would you design a reusable architectural framework that automatically detects gaps between discovered infrastructure capabilities and available analytical capabilities, communicates those gaps honestly, and facilitates the systematic expansion of security coverage?

**Owner answer:**

> Well, I mean, I don't really have enough information to actually fix it. So, if we're lacking information on this, what I need to do is get human in the loop. There are limitations to AI technology, and it's not really here for making novel decisions. Having said that, I think I should make sure if I understand the network connections, put as much information out there as possible, and, you know, show the limitations in various Secure Now categories, represent that it's an unknown node type, show it in the diagrams, but, you know, just show it as an unknown, and make sure that it's notifying the Secure Now team as soon as possible, so we can develop a strategy to remediate this.

**Assessment:** 90%; level 7 → 8. Preserve discovered facts, known relationships and explicit limitations; involve engineering rather than inventing unsupported security conclusions.

**Refinement:** Shared versioned analytical capability registry; compare resource/property/security dimensions with engine support; distinguish evaluated, partial, unsupported, failed and not applicable. Show unknown resources in diagrams; report scope and coverage; deduplicated engineering escalation and governed coverage expansion.

**Invariant:** Unsupported is never implicitly secure.

**Backlog:** FND-103–106, [PR #8159](https://github.com/joefrancisGA/ArchLucid/pull/8159); builds on FND-003/017/038/077.

### AQ-002 — Historical impact of a defective analytical component

**Question (level 8):** Suppose a defect is discovered in a widely reused architectural component responsible for evaluating Azure identity permissions. Hundreds of previously issued security assessments may have been affected, but you do not know which conclusions were incorrect. How would you design an architectural framework that automatically identifies potentially affected historical findings, prioritizes their revalidation, and notifies affected customers without unnecessarily invalidating reliable assessments?

**Owner answer:**

> Well, if we have already implemented something that records intermediate results and reprocesses things for that component and upstream components, then we can automatically find those problems, and we should. But unless the outcome and the recommendations change, we have no reason to notify a client.

**Assessment:** 90%; level 8 → 9. Reuse historical intermediate results, dependency tracking and materiality-based notification.

**Refinement:** Reverse index component/version to affected assessments; reuse unaffected upstream stages and recompute defective stage plus affected downstream stages. Compare findings, severity, recommendations, confidence and coverage. Append corrections without rewriting original sealed results. Material loss of substantiation and contractual/regulatory duties can warrant notice even when recommendations do not change.

**Invariant:** A defect initiates scoped impact investigation, not indiscriminate invalidation.

**Backlog:** FND-107–111, [PR #8163](https://github.com/joefrancisGA/ArchLucid/pull/8163); FND-075/076/083/084/094–097 and TB-972–974 quality-gate migration.

### AQ-003 — Contradictory authoritative evidence

**Question (level 9):** Suppose two authoritative Azure evidence sources provide contradictory information about a customer's security configuration. One indicates that a storage account permits public access; the other indicates that public access is prohibited. Both sources are authenticated, and neither can immediately be dismissed as unreliable. The discrepancy could result from collection timing, configuration inheritance, eventual consistency or differing interpretations of the same security property. How would you design a reusable architectural framework that resolves contradictory evidence, establishes which assertions deserve greater authority, and prevents uncertain conclusions from being presented as established facts?

**Owner answer:**

> Well, if I have an LLM that's dislices some of the data, I can't rely on that as deterministic. So I would have to rely on a deterministic assessment. If the deterministic assessment cannot be done with the existing code base, then that's going to have to result in human in the loop. The assertions, if they are conflicting, the assertion that is the most severe and has the most drawbacks to the organization should be emphasized. But it should also be emphasized as inconclusive and offer more honest information to the stakeholder.

**Assessment:** 90%; level 9 → 10. Distinguish factual certainty from investigative urgency; deterministic evidence first; human adjudication for consequential unresolved conflicts.

**Refinement:** Property-specific source authority, scope, provenance, freshness, effective versus desired configuration, policy inheritance and bounded read-only reconciliation. Report competing assertions, potential consequences and verification steps; LLM suggestions cannot establish factual authority.

**Invariant:** Severity determines investigative priority, not factual authority.

**Backlog:** FND-112–116, [PR #8166](https://github.com/joefrancisGA/ArchLucid/pull/8166); FND-064/067/069–072/079/080.

### AQ-004 — Operational consequences of security remediation

**Question (level 10):** Suppose SecureNow correctly identifies a critical security vulnerability and recommends a remediation. However, implementing that remediation could interrupt a customer's mission-critical production application because of an operational dependency that SecureNow has not discovered. How would you architect a reusable framework that evaluates the potential operational consequences of security recommendations before presenting them to customers, particularly when dependency information is incomplete?

**Owner answer:**

> We already identified several parts of an integer algorithm that would help to determine appropriate courses of action. I think this is really just an extensible part of that. But I think we want to have certain default rules and allow the customers to adjust them. But we also, if the dependency information is complete, simply state that the dependency information is complete and allow the customer to drill down and get more information on it.

**Assessment:** 85%; level 10 retained. Extend existing mixed-integer portfolio optimization; customer defaults and adjustments; evidence drill-down. Missing: explicit response to incomplete dependencies.

**Refinement:** Operational dependency graph, scoped completeness assessment, counterfactual blast radius, governed hard constraints and customer preferences, uncertainty-aware optimization, lower-disruption alternatives, preflight/rollback and human review. Completeness must be qualified by actual discovery scope.

**Invariant:** Unknown operational risk is not zero risk; security improvement must not create unacceptable or insufficiently understood operational risk.

**Backlog:** FND-117–123, [PR #8166](https://github.com/joefrancisGA/ArchLucid/pull/8166); [portfolio optimization](REMEDIATION_PORTFOLIO_OPTIMIZATION.md), FND-087–093.

### AQ-005 — Cumulative security deterioration

**Question (level 10):** Suppose SecureNow discovers that a customer's security posture has gradually deteriorated over six months. No individual configuration change was sufficiently significant to trigger a critical alert. However, the cumulative effect of dozens of minor changes has created a substantial attack surface that did not previously exist. How would you design a reusable architectural framework that detects cumulative security deterioration, distinguishes meaningful trends from ordinary infrastructure fluctuations, and alerts customers before the accumulated risk becomes unacceptable?

**Owner answer:**

> Well, we have to determine cumulative, and it's about timing. So what I would actually want to do is have an event sync, call it Event Hub, whatever, Big Red. But what that would do is it sees changes to infrastructure, audits them against the potentially applicable attack paths, and reassesses only those parts that have an intermediary data that is affecting this path. If there is no material change in security, there's really nothing to say other than to log the action.

**Assessment:** 85%; level 10 retained. Event-driven changes, affected path mapping, selective recomputation and materiality-based alerting. Missing: longitudinal measurement.

**Refinement:** Reliable change ingestion and periodic reconciliation, versioned comparable baselines, deduplicated exposure history, rolling-window net deterioration, absolute/rate/persistence thresholds and hysteresis. Distinguish noise, estate growth and model/coverage changes. Event Hubs is an adapter candidate, not required new infrastructure.

**Invariant:** Individually immaterial changes can collectively constitute material security deterioration.

**Backlog:** FND-124–129, [PR #8170](https://github.com/joefrancisGA/ArchLucid/pull/8170); IE-06, SA-13, FND-083–086.

### AQ-006 — Temporal consistency of distributed evidence

**Question (level 10):** Suppose SecureNow collects security evidence from thousands of Azure resources. Different portions of the inventory are collected at different times, during which the customer's infrastructure continues changing. Consequently, the resulting architecture graph may describe a combination of configurations that never actually existed simultaneously. How would you design a reusable architectural framework that detects temporal inconsistencies, establishes the reliability of collected snapshots, and prevents attack-path conclusions based on incompatible observations?

**Owner answer:**

> Well, because it's continuing to evolve, we have to catch the evolutions. We already described an event-based mechanism. The event-based mechanism captures a snapshot of a combination of configurations at a point in time. Now, it is, of course, theoretically possible that things are changing so fast on a particular route, like, say, during a deployment, that we don't care. Okay. In fact, we may even want to have a facility for maintenance windows. Having said that, we know that things will stabilize eventually, and as a result, we simply work on what we know at the time through an event-based or time-based snapshot collections. And if we have incompatible observations based on temporal inconsistencies, well, simply we can't really say what the incompatible observations are, but if we cannot resolve them with an LLM, then we have to resort to deterministic means or be honest about what we cannot conclude successfully.

**Assessment:** 85%; level 10 retained. Reuse event/time collection, maintenance windows, and transparent limitations. Event collection does not guarantee atomic snapshots or eventual stabilization; deterministic reconciliation precedes LLM hypotheses.

**Refinement:** Observation times versus validity intervals, resource versions, event completeness, coherence classification, joint temporal compatibility of path predicates, bounded targeted recollection, maintenance-aware alert handling, downstream uncertainty propagation. Model sequential attack paths separately when their order and persistence prerequisites are supported. Never suppress actual critical exposure solely due to maintenance.

**Invariant:** Do not establish an attack path from unsupported or incompatible temporal observations.

**Backlog:** FND-130–135, [PR #8170](https://github.com/joefrancisGA/ArchLucid/pull/8170); FND-019/064/114/124–125.

### AQ-007 — Conditional risk acceptance and reconsideration

**Question (level 10):** Suppose a customer formally accepts the risk associated with a particular security vulnerability. Six months later, the vulnerability still exists, but changes elsewhere in the infrastructure have significantly increased its potential impact. The original risk acceptance remains active, causing the vulnerability to receive insufficient attention. How would you architect a reusable framework that automatically determines when previously accepted security risks require reconsideration, without unnecessarily reopening every historical risk acceptance decision?

**Owner answer:**

> Well, I'm monitoring changes in the architecture anyway, and I have the intermediate results. Okay, so that's helpful. But then what I want to do is recalculate from the intermediate result that this particular component has affected. And I'm not necessarily going to calculate it all the way to the end. What I really want to do is find out. I just want to calculate it to the point where I get intermediate results that differ from previous intermediate results. If the overall upstream previous intermediate results do not change, I drop it. If the previous intermediate results do change, I continue to calculate all the way to the end, or at least until the point where previous intermediate results converge.

**Assessment:** 85%; level 10 retained. Correct incremental computation and safe semantic convergence approach. Missing: governed risk acceptance lifecycle.

**Refinement:** Capture approved scope, baseline severity, reachability, asset criticality, compensating-control predicates, rationale and expiry. Revalidate affected conditions, including independent expiry/policy triggers; reopen for material change or insufficient substantiation, not blanket invalidation. Preserve original decision and require authorized fresh approval for renewal. Existing RiskExceptionRecord and TB-2193 expiry reminders are reuse anchors.

**Invariant:** Risk acceptance is conditional upon the continued validity of its supporting assumptions and approval.

**Backlog:** FND-136–140, [PR #8170](https://github.com/joefrancisGA/ArchLucid/pull/8170); TB-059/TB-2193, FND-083–086.

### AQ-008 — Systemic root causes and durable remediation

**Question (level 10):** Suppose SecureNow identifies 500 security vulnerabilities across a customer's infrastructure. Subsequent analysis reveals that 350 of them originate from a small number of defective shared Terraform modules. Remediating individual resources would be expensive, inefficient and potentially temporary, because subsequent deployments could recreate the vulnerabilities. How would you architect a reusable framework that identifies common systemic root causes, distinguishes them from individual resource defects, and recommends durable corrections at the appropriate architectural layer?

**Owner answer:**

> The point here is to understand really that an attack path consists of nodes and communications between the nodes. It's a graph algorithm, or a graph. So what we are looking at are problems with either the resource node or the communications between two resource nodes. So what we are going to do is we keep track of both the nodes and the connections, and as we compile our entire list of security remediation problems, we'll note some commonalities, and those are the nodes or communication paths that we actually want to remediate for the durable correction.

**Assessment:** 85%; level 10 retained. Identify common node/edge remediation opportunities. Distinguish shared exposure points from upstream causes.

**Refinement:** Extend graph with deployed-by, configured-by, governed-by and derived-from relations to versioned IaC modules, resolved inputs, pipelines and policy. Verify causal attribution independently; compare safe source-level and resource-level options, deduplicate benefit, and separately verify source correction, deployment, runtime effectiveness and recurrence prevention.

**Invariant:** Correct at the highest verified causal layer providing durable benefit without unacceptable operational consequences.

**Backlog:** FND-141–145, [PR #8182](https://github.com/joefrancisGA/ArchLucid/pull/8182); FND-088, SA-12, existing Terraform import and workbench. PR was open at compilation.

### AQ-009 — Second-order security and resilience risk

**Question (level 10):** Suppose SecureNow recommends a security control that successfully eliminates several known attack paths. However, the control itself introduces a new dependency upon a centralized identity service. That dependency creates a new concentration of risk and a potential single point of failure. How would you design a reusable architectural framework that detects second-order security and resilience risks introduced by otherwise beneficial security remediation recommendations?

**Owner answer:**

> I really have no idea.

**Assessment:** Level 10 → 9; no numeric score was recorded. Corrective lecture:

Treat every proposed remediation as a graph transformation in an isolated, pinned counterfactual state. Reassess eliminated and newly introduced attack paths; reassess shared failure domains, dependency concentration, redundancy and cascading failures; simulate unavailability and compromise of newly introduced services; compare alternatives with the existing constrained portfolio optimizer. Articulation points, dominators and minimum cuts may assist where the graph correctly represents directed dependency and failure semantics. A beneficial control can introduce identity-service compromise blast radius or a shared availability dependency; do not equate graph centrality with a demonstrated single point of failure.

**Invariant:** Every proposed security remediation should itself undergo security and resilience assessment.

**Backlog:** FND-146–150, [PR #8182](https://github.com/joefrancisGA/ArchLucid/pull/8182), added as Critical QA/stabilization following this question. FND-146 extends evidence-bound shared trust and failure-domain graph modeling; FND-147 covers counterfactual security/resilience deltas; FND-148 covers deterministic concentration and N-1/selective N-2 contingency evaluation; FND-149 integrates introduced risks into existing portfolio selection and safety gates; FND-150 covers independent regression and post-remediation assurance. Reuse foundations FND-045/088–093/117–123, TB-2412–2415 and SN-QA-04 rather than create parallel infrastructure. Backlog requirements only; no implementation or test execution is claimed.

### AQ-010 — Stateful logical feasibility of complete attack paths

**Question (level 9):** Suppose SecureNow identifies an attack path consisting of five individually verified graph edges. However, exploiting the first edge requires one identity, exploiting the second requires a different identity, and subsequent edges require permissions that neither identity possesses. Every individual edge is technically valid, but the complete attack path may be impossible to execute. How would you architect a reusable framework that verifies the logical feasibility of an entire attack path rather than merely establishing the validity of its individual nodes and edges?

**Owner answer:**

> Well, the attack path is not going to be feasible if it is executed with different identities. So we'll actually have to determine the identities and account for them when validating the attack path.

**Assessment:** 85%; level 9 retained. Correctly identified identity and permission continuity as essential to path feasibility. The same identity is not required throughout when an independently substantiated identity transition is achievable from the preceding state.

**Refinement:** Extend existing graph traversal with explicit security state: current identity, effective permissions and acquired capabilities, scoped resources, transition prerequisites, authorization/deny constraints, and temporal compatibility. Validate each transition against the preceding state and propagate only capabilities demonstrably acquired by that transition. Treat role assumption, managed identity access and other identity transitions as evidence-bound possibilities, not automatic identity substitution. Distinguish verified feasible, infeasible within tested scope, and inconclusive paths; retain evidence and bounded-search limitations. Use state-aware reachability with safe equivalence/pruning rather than independent edge validation; preserve relevant state differences to avoid false paths or missed feasible alternatives. No customer mutation.

**Invariant:** Every step in an attack path must be achievable from the security state established by preceding steps.

**Backlog:** FND-151–156, [PR #8188](https://github.com/joefrancisGA/ArchLucid/pull/8188), added as Critical QA/stabilization. FND-151 defines evidence-bound security state and transition contracts; FND-152 validates identity continuity and effective authorization; FND-153 checks whole-path feasibility; FND-154 covers bounded state-aware traversal, sound pruning and incremental reuse; FND-155 enforces path authority and evidence-linked reporting; FND-156 supplies independent reference-oracle regression assurance. Reuse existing SA-03/05/06/07/13, SecurityEvidencePath/hop, synthetic Azure worlds and FND-069/071/077/083/086/112–116/130–135. The documented SA-06 shared-identity/resource join and weakest-hop confidence are not by themselves proof of logical feasibility; current runtime coverage requires verification. Backlog requirements only, not implementation or test results.

### AQ-011 — Value-of-information-driven adaptive analysis and computational budgets

**Question (level 9):** Suppose SecureNow has identified a critical security exposure, but collecting enough additional evidence to establish its precise severity would require substantial computational resources, expensive AI processing and extensive Azure API calls. Meanwhile, hundreds of other potentially serious findings also require investigation. How would you architect a reusable framework that dynamically allocates analytical resources according to the expected value of obtaining additional information, while preventing computational budget constraints from concealing potentially critical security risks?

**Owner answer:**

> I think the real secret here is going to be combining the concepts of a zero trust model along with having some type of budget cap, the budget cap that you can tolerate most effectively. The budget cap could be discretionary. Where I suggest a zero trust model is that if you have something that seems suspicious, and you cannot establish that it is not suspicious, then you must continue to assign it the highest potential severity, but also assign a probability to it, or simply suggest that it is inconclusive. It is important to understand that some problems are intractable. That is, they are NP-complete. So you have to recognize NP-completeness and understand that, you know, it's okay to get it close on occasion. You don't need perfect security; you just need better security than the people that are attacking you.

**Assessment:** 85%; level 9 retained. Correctly identified governed discretionary budgets, conservative handling of unverified potential exposure, explicit inconclusive outcomes and practical bounded/approximate computation. The missing element is an explicit value-of-information scheduling method. Maximum plausible severity is an investigative priority bound, not confirmed severity; numerical probabilities require defensible calibration. NP-completeness is a worst-case complexity property, not proof that every instance is practically intractable. Risk adequacy is determined by customer objectives, obligations and residual exposure, not a claim of being more secure than attackers.

**Refinement:** Reuse existing adaptive analysis, verification, dependency, caching and budget infrastructure. Rank candidate read-only evidence acquisitions by estimated marginal decision value (e.g., reduction in uncertainty or avoidable decision loss) relative to cost; a simple priority heuristic is P_i = V_i / C_i for positive costs. Treat this as a heuristic rather than proof of optimal allocation. Where probability/utility calibration is unavailable, use explicit ordinal estimates, bounds or scenario-based priorities; do not invent probabilities. Account for dependent evidence, reusable results, diminishing returns, API quotas, compute/token/time limits, and tenant-scoped budget authorization. Reserve capacity and enforce mandatory investigation/escalation for materially plausible critical exposures, avoid starvation, and use cheap deterministic checks before expensive model calls where justified. Reprioritize as evidence arrives. Distinguish confirmed severity, plausible severity range, coverage, uncertainty, budget exhaustion and incomplete search; preserve unresolved exposure with evidence-linked next steps and human escalation, not a secure conclusion. Bounded search, heuristics and approximation must disclose limits and be independently validated. No customer mutation.

**Invariant:** Computational budget exhaustion must never convert an unresolved security exposure into an apparently secure condition.

**Backlog:** FND-157–162, [PR #8259](https://github.com/joefrancisGA/ArchLucid/pull/8259), added as Critical QA/stabilization. FND-157 defines evidence-acquisition candidate and marginal information-value contracts; FND-158 covers dynamic scheduling and staged depth; FND-159 governs multi-resource admission, reservations and critical-risk capacity; FND-160 preserves unresolved exposure and budget-exhaustion honesty; FND-161 defines bounded approximation and stopping rules; FND-162 provides independent scheduling, budget and safety regression assurance. Reuse FND-043/072/074–077/083–086/154, TB-2411/TB-2414, existing SemanticVerificationBudget and INV-004 reserve/settle infrastructure. The existing semantic budget reserves capacity for High/Critical findings, but comprehensive multi-resource value-based scheduling remains unverified. Backlog requirements only, not implementation or test results.

### AQ-012 — Budget-constrained historical revalidation and proof of unaffected scope (follow-up to AQ-002 and AQ-011)

**Question (level 9):** Suppose ArchLucid discovers that a shared analytical component has been producing subtly incorrect results for six months. Hundreds of historical assessments may have been affected. However, the precise impact varies depending on the configuration, infrastructure characteristics and analytical execution path of each assessment. Reprocessing every historical assessment would be prohibitively expensive. How would you design a selective historical revalidation strategy that identifies which assessments require correction, prioritizes the most consequential cases, and provides defensible evidence that unaffected assessments remain trustworthy?

**Owner answer:**

> Well, the revalidation strategy would have to account for the variables. Okay, this is going to require basically some new development, however small, just to account for the analytical component failure. So, what we have to do is we have to have some scoring, and we have to look at the expense of revalidating each result. And we develop a GPU cost estimate based on the configuration infrastructure characteristics and analytical execution path, and we only revalidate those items that would fall under the maximum allowed GPU allocation.

**Assessment:** 65%; level 9 retained. Correctly identified assessment-specific variables, development needed to support defect-specific evaluation, scoring, and bounded compute. Cost eligibility alone does not establish defect applicability, materiality, or trustworthiness; an expensive potentially critical assessment must not be silently omitted. Estimate actual relevant resource costs (not necessarily GPU-only).

**Refinement:** Reuse the historical reverse dependency index, pinned execution descriptors and stage lineage to identify affected component versions and defect-trigger conditions. Distinguish demonstrably unaffected, potentially affected, confirmed affected and unknown/incomplete lineage; a defensible exclusion requires complete relevant lineage and evidence that the defect cannot influence the conclusion, not merely absence of an observed failure. Conservatively include negative dependencies and downstream conclusions. Prioritize by plausible decision impact, customer obligations, severity and uncertainty subject to governed multi-resource reservations, using incremental cost and shared recomputation opportunities to improve scheduling. Reuse verified unaffected checkpoints and recompute impacted stages against authorized pinned historical evidence with independent semantic comparison. Preserve immutable originals, link corrected/superseding dispositions, and escalate unresolved material risks and notification obligations even when compute is exhausted. Use scoped independent fixtures for false exclusion, costly critical cases, incomplete provenance, and equivalent incremental/full recomputation. No customer mutation.

**Invariant:** Budget exclusion is not evidence of unaffected status; an assessment may be classified demonstrably unaffected only on sufficient causal and provenance evidence within the declared scope.

**Backlog:** Existing FND-107–111 (historical defect impact/revalidation, comparison, immutable correction and notification), FND-094–097 (historical reproducibility), FND-083–086 (selective recomputation) and FND-157–162 (adaptive value, budget and unresolved-risk safeguards) already cover the principal requirements. This follow-up refines their combined application; no duplicate backlog entry or implementation is proposed. No product verification was performed.

### AQ-013 — Version-aware security scoring and methodology-versus-posture attribution

**Question (level 9):** Suppose SecureNow introduces a new analytical engine that consistently produces more accurate security assessments than its predecessor. However, the new engine assigns substantially different severity scores to certain vulnerabilities, making historical security posture trends potentially misleading. Customers might interpret a sudden increase in critical findings as deterioration in their infrastructure when, in reality, only the analytical methodology has improved. How would you architect a version-aware security scoring and historical comparison framework that distinguishes genuine changes in customer security posture from changes in analytical methodology, without concealing newly discovered risks?

**Owner answer:**

> Well, my analytical engine is in effect going to be a pipeline. So one can reasonably assume that certain characteristics of the pipeline, or certain elements of the pipeline, will be same across both versions of the engine. So if we take a subset of the pipeline and we compare it at various points within the pipeline, and we see some significant differences in the scores, then we know it's that particular new algorithm, or algorithmic section, that has generated a distinctive change. I may be missing a couple things here, but I don't think I'm going to score well here.

**Assessment:** 82%; level 9 retained. Pipeline decomposition, intermediate comparisons and reuse of compatible unchanged stages are valuable. The missing element is controlled separation of environmental change from methodology change. A difference at a stage identifies a candidate source, not necessarily an independently verified causal mechanism: upstream inputs, configuration, policy, coverage and interactions may have changed.

**Refinement:** Pin historical and current evidence, effective scope, policy, scoring rubric, component versions, configuration, coverage and provenance. Where authorized, reproducible and semantically compatible, compare both old and new analytical methodologies on both historical and current snapshots. Within-method comparisons isolate observed posture changes; within-snapshot comparisons isolate methodology effects. Explicitly distinguish interactions or attribution that depends on reference method; if scores have incompatible units or definitions, use comparable finding-level evidence and independently validated common-rubric re-expression rather than subtracting incompatible scores. Reuse stage dependency and semantic fingerprint infrastructure only when inputs, contracts and lineage establish validity. Use controlled stage substitutions where compatible and independently verified; report uncertainty or unavailable comparisons instead of inventing historical evidence. Preserve original sealed as-issued scores and versioned analytical methodology. Present separately labeled common-method trend, methodology-change attribution, newly detected or reclassified risks, coverage changes and unresolved comparability, with drill-down evidence. Do not conceal current substantiated critical findings to smooth a historical trend; distinguish newly detected from newly introduced exposure and apply governed materiality/notification requirements. Verify unchanged infrastructure with methodology-only shifts, actual deterioration, combined changes and interactions, new coverage, incompatible versions, unavailable historical inputs and tenant isolation. No customer mutation or unsupported causal claims.

**Invariant:** A change in analytical methodology must not be represented as a change in customer infrastructure, and comparability adjustments must never suppress substantiated current risks.

**Backlog:** FND-126 already requires versioned comparable posture baselines and distinguishing model/policy/scope changes from observed state changes. The four-way comparison and stage-attribution approach refine that requirement in conjunction with FND-078–082 (paired engine evaluation and independent verification), FND-083–086 (stage lineage and compatible reuse), FND-094–097 (historical reproducibility), FND-109–111 (materiality, immutable corrections and notification), and FND-127–129 (cumulative deterioration and associated assurance). No duplicate backlog row or implementation is authorized by this examination. Product execution and coverage were not verified.

### AQ-014 — Indirect prompt injection and separation of evidence provenance from instruction authority

**Question (level 9):** Suppose SecureNow collects infrastructure documentation, resource tags, configuration descriptions and other textual evidence from a customer's Azure environment. Some of that content contains malicious instructions deliberately designed to influence the AI analytical engines into overlooking security vulnerabilities or producing misleading conclusions. The content originates from authenticated Azure resources, making it appear trustworthy. How would you architect a reusable security boundary that distinguishes trustworthy evidence provenance from trustworthy evidence content, preventing malicious instructions from influencing analytical decisions without discarding legitimate infrastructure information?

**Owner answer:**

> Perhaps I could guess at this, but I have to honestly say that I really don't know.

**Assessment:** Unanswered; level 9 → 8. Corrective lecture: authenticated provenance and integrity do not grant instruction authority or establish factual truth. Treat customer-controlled evidence, including retrieved text and prior model outputs, as untrusted data.

**Refinement:** Reuse the existing customer-content prompt composition and host-side confinement contracts. Preserve scoped original evidence, source identity, field provenance and integrity; derive bounded, typed facts and safely framed text for model consumption, recording truncation/redaction and lost coverage. Keep trusted task objectives, policies and tool authorization outside evidence-controlled fields. Delimiters, sanitization and content classifiers are defense-in-depth hygiene, not a proof of isolation inside a language model. Prevent untrusted content and model output from choosing tools, widening tenant scope, changing policy, suppressing deterministic findings or acquiring decision authority. Enforce host-side least-privilege tool dispatch, validation of typed outputs, independent deterministic evidence and authority/commit gates, with human review for material inconclusive claims. Preserve legitimate factual content and distinguish an injection warning from a confirmed infrastructure vulnerability. Test malicious and benign text, encoded/multilingual content, retrieval and multi-agent propagation, false negatives and false positives, attempted policy/tool/scope changes, preservation of deterministic findings and incomplete evidence handling. Verify actual coverage and do not claim all influence on generated prose is impossible.

**Invariant:** Evidence provenance and integrity never confer instruction authority; untrusted evidence or model-generated prose cannot override independently enforced analytical, authorization or decision policy.

**Backlog:** Existing FND-039 (model governance and prompt-injection defenses), FND-069–073 (independent verification and authority safeguards), and the documented [customer-content prompt composer contract](../library/CUSTOMER_CONTENT_PROMPT_COMPOSER_CONTRACT.md) (TB-949) and [LLM ingress/confinement contract](../library/LLM_TRUST_BOUNDARY_INGRESS_CONFINEMENT_CONTRACT.md) (TB-997, TB-950–952, TB-998). The repository contains CustomerContentPromptDelimiters and documents residual influence on finding prose and incomplete side-effect inventory assurance. These are source/document observations, not executed verification or a claim of cross-product enforcement. Extend existing controls and evaluate coverage gaps before proposing separate implementation requirements; no duplicate backlog row added.

### AQ-015 — Customer-specific remediation feasibility and capability constraints

**Question (level 8):** Suppose SecureNow identifies a critical security vulnerability and generates a technically correct remediation recommendation. However, the recommendation depends on an Azure service capability that is unavailable in the customer's subscription tier, geographic region or regulatory environment. How would you architect a reusable remediation feasibility framework that ensures recommendations are not only technically correct but also practically achievable within each customer's operational constraints?

**Owner answer:**

> Um, I could guess at this one, but I'm really not sure.

**Assessment:** Unanswered; level 8 → 7. Corrective lecture: technical effectiveness, implementation feasibility, operational acceptability and authorization are distinct.

**Refinement:** Reuse the existing feasibility verdict, evidence, remediation dependency, policy and
portfolio mechanisms. Define versioned, provider-specific capability and action prerequisite contracts
that identify required service/SKU/feature, region/cloud, subscription entitlement and resource-provider
registration, quota/capacity, resource state/API compatibility, effective policy and regulatory
constraints, authorized execution permissions, dependencies, migration and cost implications.
Distinguish authoritative general service documentation from current subscription-specific evidence;
perform authorized read-only scoped checks and record provenance, freshness, unknowns and
contradictory evidence. Evaluate each prerequisite deterministically where feasible as satisfied,
unsatisfied or unknown; distinguish feasible within verified scope, infeasible under current
constraints, conditional on identified prerequisites, and inconclusive. Evaluate technical risk reduction
separately, preserve the vulnerability even if no feasible remediation exists, and offer
evidence-supported alternatives, compensating controls or staged prerequisite changes with their own
cost, operational risk and approval needs. Feed only verified eligible actions into an executable-ready
portfolio; conditional candidates may be explored explicitly without treating them as approved actions.
Revalidate mutable prerequisites before any separately authorized execution. Never infer entitlement
from public region availability or infer legal compliance from a region label. Test unavailable
SKU/region/cloud, policy denial, quota exhaustion, missing permissions/evidence, dependencies, scope
isolation, stale data, conflicting constraints, valid alternatives and no-feasible-option outcomes. No
cloud mutation.

**Invariant:** A technically effective remediation must not be presented as implementation-ready unless its relevant prerequisites and customer constraints are established; infeasibility never negates the underlying security risk.

**Backlog:** Related FND-087–093 (ranking, prerequisites and constrained optimization), FND-117–123 (operational constraints, uncertainty and preflight), FND-069–073 (independent verification) and existing Decisioning/Feasibility components, including IFeasibilityVerdictValidator (ADR 0050 citation/shape validation). The source search establishes the existence of related components, not complete subscription/SKU/region/regulatory capability coverage. **Owner-authorized follow-up:** FND-173–176 added as Critical QA/stabilization in [PR #8742](https://github.com/joefrancisGA/ArchLucid/pull/8742). FND-173 establishes the customer capability and entitlement evidence contract; FND-174 evaluates remediation prerequisites deterministically; FND-175 integrates feasibility and conditional alternatives into existing portfolio optimization; FND-176 establishes independent feasibility assurance. Extend the existing mechanisms and verify coverage rather than introduce competing registries or optimizers. Backlog requirements only; no product implementation, tests or builds run.

### AQ-016 — Evidence-class freshness, selective recollection and semantic invalidation

**Question (level 7):** Suppose SecureNow identifies a significant security vulnerability, but the underlying evidence was collected 30 days ago. The customer's infrastructure may have changed substantially since then, and obtaining fresh evidence requires additional Azure API calls and computational expense. How would you architect a reusable evidence freshness framework that determines when previously collected evidence remains sufficiently reliable, when selective recollection is mandatory, and how stale evidence should affect the authority of security findings and remediation recommendations?

**Owner answer:**

> The additional API calls are not too much of a concern. This is particularly true since, you know, the API calls and any CPU is going to be used at the customer's expense rather than Secure Now's expense. The computational expense is a bit of a concern. But, you know, we don't want to soak the customer for that. The computational expense can get fairly substantive. What we have to do is understand that there are certain evidence classes which could affect the findings and recommendation decisions quite substantially. For instance, if we were looking at a public IP and the public IP is gone, well, yeah, that's a fairly big one. So what we have to do is take a look at all of the evidence factors that were going into a particular remediation recommendation, and if over a period of time, okay, we want to check and see if something has been remediated, if we haven't remediated it ourselves, whatever period of time we select, but in this case it's going to be 30 days, I think the API calls are probably something that we want to do anyway, but only if there's a certain criteria met with respect to the evidence classes, with respect to the particular chain of evidence for that problem, would we want to do a recomputation. Another one that we wouldn't want to do a recomputation on is if somebody just renamed something. You know, we don't care. If an IP address changed but the characteristics are the same, we don't care. Okay, so it's a matter of appropriately categorizing evidence types.

**Assessment:** 90%; level 7 → 8. Correctly separates recollection and recomputation, evidence-class significance, dependency-aware selective invalidation, periodic verification of remediation and cost discipline. Actual API/CPU/billing allocation was not verified; customer-funded compute is still a cost and authorized quotas/limits matter. Thirty days is an example, not a universal freshness guarantee. A change in name or IP may be semantically irrelevant for one conclusion but material for identity, DNS, allowlists, routing, public exposure or other dependent conclusions. The remaining requirement is explicit freshness authority and safe treatment of missing/expired evidence.

**Refinement:** Extend the existing consumer-specific evidence freshness policy and analytical dependency/fingerprint contracts. Define versioned rules by provider/resource/property, consumer assertion, security consequence, volatility, source authority and available change signals; select bounded age, event-triggered invalidation or mandatory fresh/no-cache reads as appropriate. Record observation/effective time, lineage, source coverage, scope, consistency, and last verification. Recollect only relevant authorized evidence and negative dependencies using cheap supported change/version checks and targeted reads; periodically reconcile missed events and prioritize material exposure. Evaluate security-relevant semantic differences independently against consumer contracts rather than raw text equality; exclude display-only names only if proven irrelevant, treat deletion and IP/identity transitions according to actual dependencies, and preserve provenance even when analytical output is reused. Recompute affected stages and transitive consumers only when semantic inputs, applicable policy or validity change, reusing independently verified compatible checkpoints. If refresh is unavailable or incomplete, retain the as-observed finding and explicit stale/unknown status, severity and next steps; do not assert current exposure, remediation completion or security solely from expired evidence or a failed read. Require fresh relevant preflight before implementation-ready remediation or separately authorized execution; preserve immutable historical records and escalate consequential unresolved risks. Test material deletion, display-only rename, address-sensitive and address-insensitive consumers, missing/late events, partial collection, denied reads, stale critical findings, budget exhaustion, and incremental/full equivalence. No customer mutation.

**Invariant:** Freshness and semantic equivalence are consumer-specific; stale or missing evidence cannot establish current security or remediation success, and a change is ignorable only when its irrelevance to affected conclusions is substantiated.

**Backlog:** Existing FND-064 (consumer-specific freshness), FND-071/077 (provenance and coverage authority), FND-075–076/083–086 (dependency-aware reuse and semantic invalidation), FND-112/114 (property-specific authority and reconciliation), FND-124–125 (event-driven refresh and reassessment), FND-130/132/134 (temporal evidence, recollection and authority gating), and FND-157–160 (budget and unresolved-risk safeguards) already address the principal requirements. This examination refines their combined application; no duplicate backlog entry or product implementation added, and no test or build executed.

### AQ-017 — Conflicting remediation actions and sequential virtual-state optimization

**Question (level 8):** Suppose two individually correct security remediation recommendations become incompatible when implemented together. For example, one recommendation restricts network connectivity, while another introduces a security monitoring capability that depends on that connectivity. Each recommendation independently improves security, but implementing both could undermine the effectiveness of one or both controls. How would you architect a reusable framework that automatically detects conflicts between remediation recommendations, evaluates their combined security effects, and identifies an optimal compatible set of corrective actions?

**Owner answer:**

> I think there's a problem here, and there is too much variability in such a framework, because you're introducing new and different types of components at various times. We don't, you know, components are going to have different types of attributes, etc. So there's really no deterministic way to do this. I think what we can do is understand if we're changing a particular component, then we may be able to some extent to model that change. That is, we've already got our architecture model in memory, and what we can do is if we have changes that are sequenced, we can apply change A to the model. And then with that model in memory, or persisted, then we can evaluate the effects of the second recommendation on the persisted model. As a matter of fact, as I'm thinking through this, it's not that difficult. It is a deterministic problem, and it's a matter of sequencing the changes and using the persisted model to evaluate, to integrate change A in a virtual sense, and then using that virtual model to evaluate the effects of the second change. Now, with respect to an optimal set of actions, if we wanted to do both, I'm thinking my first thing would be to figure out which one is the more critical issue, do only that one, and then escalate to a human being for a more detailed determination.

**Assessment:** 94%; level 8 → 9. Correctly discovers virtual state transformations, sequential evaluation, interaction analysis and human escalation. Deterministic simulation is conditional on supported effect semantics and adequate evidence; unknown behavior must remain unknown. Choosing the highest-severity action first is a useful candidate heuristic, not necessarily an optimal compatible portfolio or sufficient grounds to proceed.

**Refinement:** Reuse the canonical pinned graph, action dependency contract, feasibility evaluation, isolated counterfactual simulation and solver-neutral portfolio optimizer. Represent actions as typed preconditions, state effects, affected resources/properties, read/write dependency footprints, prerequisites, exclusions and rollback constraints. Validate capability coverage; an unsupported transformation is not an identity/no-op transformation. Apply candidate actions to isolated immutable-baseline copies; evaluate A then B, B then A, single-action and viable alternative portfolios, checking intermediate as well as final security, observability, operational continuity and mandatory constraints. Recompute affected downstream and negative dependencies; preserve residual and introduced risk, distinguish modeled from observed outcomes, and count overlapping benefits once. Use deterministic conflict/prerequisite graphs and safe dependency-based pruning to reduce search, with bounded simulation and constrained optimization for nonadditive or higher-order interactions; disclose unknown model effects, untested combinations, infeasibility and optimality limits. Rank compatible portfolios by verified modeled risk reduction under approved cost, disruption, capability and governance constraints, not highest individual severity alone. Escalate consequential conflicts and no-feasible-plan cases; any real execution requires separate authorization and fresh preflight. Test order dependence, a monitoring dependency removed by isolation, individually compatible pairs with a conflicting triple, transient unsafe states, missing effect semantics, overlapping benefits and independent small-case optimum. No customer mutation.

**Invariant:** Individual remediation validity does not establish combined or sequential validity; every recommended executable-ready portfolio must satisfy applicable prerequisites and mandatory constraints throughout its modeled sequence, or disclose unresolved feasibility.

**Backlog:** Existing FND-119/121/122/143/147/149/175–176 and the [remediation portfolio optimization design](REMEDIATION_PORTFOLIO_OPTIMIZATION.md) (historical FND-087–093 references) already address the principal requirements. AQ-017 refines explicit ordering, intermediate-state safety and higher-order conflict verification. No duplicate backlog item or product implementation added. Source and documentation review only; no tests or builds executed.

### AQ-018 — Privacy-preserving cross-tenant security intelligence

**Question (level 9):** Suppose SecureNow discovers recurring security vulnerabilities and effective remediation patterns across hundreds of different customer environments. Collectively, this information could substantially improve the analytical capabilities of SecureNow. However, individual customers' infrastructure characteristics, vulnerabilities and remediation histories are confidential. How would you architect a shared security intelligence framework that allows SecureNow to learn from multiple customer environments without compromising tenant isolation, customer confidentiality or the ability to infer sensitive information about individual customers?

**Owner answer:**

> Well, the solution to this is not to collect take customer data [sic; intended: "collect customer data"], but to take certain customer metadata. That is, we need the tenant to send it to us. Okay, so there's going to be a transfer from the tenant itself on our jobs, running on their identity. Okay? We're not going to include any business identifying information, and we're not going to include any resource identifying information like IP addresses or names. We can identify that we had generic node collection types and patterns, but we're going to have to deliberately let go of perhaps some valuable information, simply to make sure that tenants are comfortable. And tenants can opt out of this if they want to, but that will typically mean having a very expensive isolated tenant if that's what they really want and want to pay for. And some will. I can think of certain defense industries that they want the product, but absolutely will not allow it to be shared, maybe completely air-gapped, like monitoring nuclear environments. And I've done that.

**Assessment:** 92%; level 9 → 10. Strong tenant-local minimization, least-privilege scoped contributions, removal of direct identifiers, acceptance of reduced analytical utility for confidentiality, and support for isolated deployments. Metadata and topology fingerprints can nevertheless identify a tenant through rare combinations, temporal changes, auxiliary information or membership inference. Consent withdrawal should not require purchasing physical isolation; standard hosted tenants must remain isolated and be able to decline participation. Existing accepted ADR 0031 specifically requires affirmative opt-in, default OFF; the proposed tenant-push design and broader security intelligence scope would require governed ADR reconciliation rather than silently replacing that decision.

**Refinement:** Extend the existing cross-tenant pattern library rather than create a parallel collection/analytics pipeline. Use tenant-scoped jobs to derive strictly allowlisted, coarse, typed pattern signals locally; prohibit raw evidence, free text, credentials, resource identifiers and stable customer-identifying graph signatures from shared publications. Separate contribution identity needed for consent, distinct-tenant deduplication, withdrawal and poisoning detection from aggregate consumer data; protect internal attribution, bound per-tenant contributions, authenticate the source, validate schemas, provenance and consent, and prevent malicious contributions from establishing authoritative security rules. Enforce minimum distinct-tenant support and suppress rare or overlapping cohorts; consider bounded release/query budgets, resistance to repeated differencing, and appropriately calibrated tenant-level differential privacy where justified and separately approved. Minimum cohort size alone does not guarantee anonymity. Validate learned patterns independently in synthetic or authorized tenant-local environments before promotion; treat them as candidate guidance, not proof of a finding or permission to change customer environments. Honor auditable affirmative opt-in, purpose restrictions, withdrawal and deletion/refresh guarantees; verify fail-closed publication on stale consent and discuss limitations of removing influence from previously released aggregates or trained models before promising erasure. Offer disconnected/no-egress operation, with approved signed offline update packages where appropriate, independently of ordinary opt-out; price deployment isolation separately from participation consent. Test small cohorts, overlapping/differenced queries, rare topologies, linkage and membership inference, cross-tenant authorization, contribution poisoning, withdrawal races, failed rebuilds, and no-egress mode. Do not claim absolute anonymity or authorize actual customer transfers.

**Invariant:** Cross-tenant learning must never expand access to tenant-private data or disclose attributable tenant information; participation is explicitly authorized, purpose-limited, and independently revocable.

**Backlog and decision reconciliation:** Accepted [ADR 0031](adrs/0031-cross-tenant-pattern-library.md) already specifies opt-in default OFF, allowlisted structural fingerprints, distinct-tenant k ≥ 5, restricted aggregate projection, and withdrawal from publishable aggregates within 24 hours with fail-closed publication on failed refresh. TB-880 remains in the active backlog. ADR 0031's earlier RLS/central batch-read assumptions require explicit reconciliation with accepted [ADR 0037](adrs/0037-tenant-isolation-without-rls-defense-in-depth.md), which establishes database-per-tenant isolation without SQL RLS. The owner's proposed tenant-originated contribution path is a candidate refinement requiring a new or amended/superseding ADR as appropriate. Potential distinct backlog work: tenant-local contribution contract and egress/consent enforcement; inference-resistant aggregate publication and withdrawal; independent shared-pattern validity, poisoning and privacy assurance. No duplicate backlog rows, ADR changes, implementation or customer data transfer authorized here. Source/document review only; no tests or builds executed.

**Owner-authorized follow-up (2026-12-03):** Created proposed [ADR 0105](adrs/0105-privacy-preserving-cross-tenant-intelligence.md) to reconcile ADR 0031's legacy contribution and RLS assumptions with ADR 0037's database-per-tenant architecture, retain affirmative opt-in and withdrawal obligations, and preserve ADR 0103/0104's existing customer data handoff and no-egress boundaries. The proposed tenant-originated data flow, allowed signal categories and any change to Generic InTenant egress policy require appropriate acceptance. Added Critical QA/stabilization requirements FND-181 (tenant-local contribution and consent), FND-182 (inference-resistant publication and withdrawal) and FND-183 (independent privacy, validity and poisoning assurance). Existing ADRs remain immutable; no product implementation or customer data transfer authorized. Documentation and backlog changes only.

**Owner-authorized follow-up (2026-12-03):** Proposed [ADR 0105](adrs/0105-privacy-preserving-cross-tenant-intelligence.md) reconciles ADR 0031's historical contribution architecture with ADR 0037's database-per-tenant isolation, preserving ADR 0103/0104 deployment and egress boundaries, affirmative opt-in, minimum five distinct contributors and the 24-hour withdrawal commitment. FND-181–183 are now tracked as Critical QA/stabilization requirements: tenant-local contribution and consent, inference-resistant aggregation and withdrawal, and independent privacy/pattern/poisoning assurance. ADR 0105 remains Proposed pending owner acceptance of the revised contract; no product implementation, new export authorization or customer transfers have occurred. The earlier examination record above is preserved as historical context.

**Owner-authorized training refinement (2026-12-03):** The owner stated, “I think it would be appropriate to allow the metadata to be used to train, do AI training.” ADR 0105 now proposes a narrowly scoped amendment to ADR 0056 for shared AI training on privacy-filtered, approved generalized metadata, with distinct default-off training consent, reviewed legal terms, dataset/model lineage, independent privacy and quality gates, and withdrawal/rollback handling. FND-184 tracks the training lifecycle; FND-181–183 include related consent, aggregation and assurance requirements. Tenant-private manifest training and no-egress deployment restrictions remain unchanged. Approval in principle does not authorize actual data transfer, model training or production rollout; detailed ADR acceptance remains pending.

## Earlier architecture exam topics — reconstructed appendix

These entries preserve accessible earlier context from the examination sequence. Exact wording and complete scores were not available for all entries; no quotations or invented scores are supplied. The questions are reconstructed summaries, not verbatim transcripts. They are ordered by topic/available sequence, not asserted exact timestamps. Backlog references are related requirements, not proof of implementation.

| ID | Reconstructed question | Owner response summary | Assessment/refinement and related work |
| --- | --- | --- | --- |
| AQ-R01 | How should tenant authorization be centralized and enforced across shared services? | Central authorization component with mandatory enforcement through interfaces/facades. | Authenticate and authorize before resource/cache/evidence access; explicit scope and fail-closed boundary. FND-061/068. |
| AQ-R02 | How should SQL tenant isolation be enforced? | Establish tenant context and enforce tenant filters; fail closed. | Verify every query path, pooled connection context and cross-tenant negative controls. FND-068. |
| AQ-R03 | How should common outbound transient failures be handled? | Bounded retries, backoff and circuit breaking. | Shared resilience with budgets, idempotency and failure visibility. FND-065/074. |
| AQ-R04 | How should findings from multiple engines be deduplicated? | Deterministic and semantic deduplication, with human adjudication. | Normalize identities, preserve provenance, distinguish uncertain matches and conflicting severity/remediation. FND-062/066/067. |
| AQ-R05 | How should centralized Azure acquisition and caching serve different tenants and freshness needs? | Tenant-separated cache; authenticate/authorize before any access; support no-cache and variable lifetimes. | 95%, level 5 → 6 (retrieved earlier assessment). Add request coalescing, explicit fresh bypass and timestamps. FND-061/063/064. |
| AQ-R06 | How should AI-generated security conclusions receive independent verification? | Owner did not know. | Corrective lecture: independent deterministic checks, bounded model challenge/human review, provider quality circuit breaker. FND-069–073. |
| AQ-R07 | How should partial analytical failures and recovery be handled? | Bounded retries, completion flag and durable checkpoints; dependency versions. | Distinguish partial success from complete assessment; resume affected stages, report coverage honestly. FND-074–077. |
| AQ-R08 | How should competing analysis engine versions be evaluated? | LLM judge for triage only; cheapest deterministic proof/disproof of disagreement; human engineering adjudication. | Pinned paired baselines, sample agreement checks, golden corpus and severity-weighted promotion gate. FND-078–082. |
| AQ-R09 | How should intermediate results support selective recomputation? | Dependency DAG, invalidate affected results, serialize intermediates where cost-effective. | Track negative dependencies, semantic early stop and full/incremental equivalence. FND-083–086. |
| AQ-R10 | How should remediation portfolios be mathematically optimized? | Proposed differential equations, adjustable weights, dependencies and explainability. | 80%, level 8 retained. Discrete action selection favors constrained mixed-integer/constraint optimization; clarify risk proxy, Pareto tradeoffs and independent verification. FND-087–093; [design](REMEDIATION_PORTFOLIO_OPTIMIZATION.md). |
| AQ-R11 | How can historical analysis be reproduced when a model or provider is retired? | Owner did not know. | Level 8 → 7. Separate sealed reconstruction, recorded-input deterministic replay and independent revalidation; preserve approved artifacts and retention constraints. FND-094–097; [design](HISTORICAL_ANALYTICAL_REPRODUCIBILITY.md). |

## Related records and limitations

- [Active technical backlog](../ACTIVE_TECHNICAL_BACKLOG.md) is authoritative for tracked work and priority.
- PR links identify the documentation changes that recorded the associated requirements; current merge/implementation status must be independently checked. No implementation or test-success claim is implied.
- The overlapping portfolio optimization prompt that the owner identified as a repeat was not counted as a separate completed question.
- Earlier exchanges not present in the available transcript or recovered summaries may need to be appended later if original material becomes available.
