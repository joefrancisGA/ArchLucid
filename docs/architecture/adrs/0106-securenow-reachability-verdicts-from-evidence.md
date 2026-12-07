> **Scope:** ADR 0106 — SecureNow reachability claims in customer-facing explanations.

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0106: SecureNow renders reachability verdicts from evidence

- **Status:** Proposed
- **Date:** 2026-12-07

## Context

An intended path is derived from stored cloud configuration. A recorded public IP, a control-plane path, and an actual external connection are different facts. A model can cite the right inventory row and still upgrade “public IP recorded” to “reachable from the internet.”

[ADR 0082](0082-decision-grade-provenance-fail-closed.md) governs finding provenance. [ADR 0099](0099-semantic-support-llm-judge-default-on-finalize.md) leaves semantic review advisory at finalize. Neither makes a cited model sentence an authoritative customer-facing verdict.

## Decision

Application code owns the customer-facing reachability verdict. It classifies the evidence as recorded configuration, intended reachability inferred from configuration, or observed reachability supported by trusted connection evidence. A model may propose a typed configuration claim for existing verification, but it cannot author or strengthen the verdict. A disclaimer, valid citation, or `Confirmed` path-confidence label is not a substitute for verification.

The first enforcement point is publication of a new SecureNow **intended reachability** path explanation. Code writes the summary from the scoped, snapshot-bound path hops, keeps independently verified configuration facts, and uses the existing stored remediation details without publishing free-form model hypotheses or advice on this route. An unmatched hop cannot support a public-IP assertion. The API and inspector consume the same persisted summary. Any export that adopts this explanation must reuse the persisted verdict rather than generate or reinterpret it.

This path has no trusted live-test record today. Its verdict therefore says that live reachability was not tested, including when a public IP and an intended path are both supported. Any future observed verdict must bind approved evidence to the scoped resource, endpoint, protocol, port, source vantage point and observation time. A failed attempt must not be rendered as global unreachability.

## Trade-offs

Deterministic rendering prevents unsupported text from becoming a verdict and keeps downstream consumers consistent. This gives up free-form executive wording on intended paths and makes new evidence classes explicit engineering work instead of prompt edits. Positive configuration facts remain visible so the guard does not reduce every result to “unknown.”

## Constraints

Reuse project-scoped repositories, path materialization, existing verification, and the explanation response. This decision does not add active probes, change Free Edition scope, rewrite historical records, add a new evidence store, or change seal/commit, tenant access, AI budget, or release gates. Other explanation kinds and independently built reports are outside the first implementation.

## Expected impact

**System and security.** A valid inventory citation with unsupported model prose cannot yield a live verdict in a newly generated intended-path explanation. A valid, independently verified configuration fact still appears without being presented as live state.

**Operations and cost.** No network traffic is generated to assess live reachability. Existing provider use and scoped property verification continue without an additional model call. Operators get an explicit tested/not-tested distinction instead of having to infer it from a score.

**Teams.** Report and export owners have one verdict to reuse, and QA can exercise the difference with synthetic data. Walkthrough reviewers can ask whether a reader understands that the public-IP statement does not establish live reachability.

## Consequences

- **Positive:** UI and downstream consumers of this artifact can present the same bounded claim.
- **Negative:** Model-written narrative for intended paths is not part of the published artifact.
- **Follow-up:** Apply the same contract when a new export adopts this artifact or a future authorized observation source becomes available.
