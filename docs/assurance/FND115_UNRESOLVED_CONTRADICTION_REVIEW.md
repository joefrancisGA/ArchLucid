> **Scope:** Scoped report and human-review handoff for unresolved normalized evidence conflicts. It does not establish exposure, convert judgment into proof, or activate live collection.

# FND-115 — unresolved contradiction review

The workflow runs the FND-114 reconciler and projects an inconclusive or not-testable dispute only when both sides agree on scope, resource, property, semantics, plane and applicable time. It preserves the actual alternatives, sources, provenance, time intervals, original evidence references and lineage. Severity and business materiality affect queue order only. No probabilities or affirmative/negative exposure verdict are generated.

The shared report carries a neutral API/UI view model, a diagram annotation that is not a graph edge, an export notice, and an advisory checklist finding. Authority callers can insert the note into a still-building, matching snapshot and mark its coverage incomplete. This attachment cannot mutate a sealed or completed snapshot and does not add a decision-grade finding. Product-specific mounted screens and existing export/diagram producers must explicitly consume these projections. This change does not claim those integration points are active.

For a material case in a current workflow with an authorized evidence pin, FND-106's scoped engineering repository stores the queue item and links the assessment and evidence artifact. It can send the existing opaque case-ID/severity outbox record. The scope and artifact pin come from an authorized caller, not from public input. Historical reports do not create queue entries through the workflow. The demo repository remains a no-op.

An authenticated project reviewer can use the existing engineering review action. For an evidence contradiction, `expert_judgment` and `unresolved` both require a rationale and a cited assessment already linked to that exact tenant/workspace/project case. The repository checks the linkage within the locked review transaction. The existing review event field `proofAssessmentId` carries the citation for these two codes. It is not copied into the case proof fields and does not represent deterministic proof. Both codes keep the case triaged. Neither can record a verified coverage gain or close the factual conflict. The existing append-only review and transactional outbox paths are reused. No new route, schema, public collector, or notification dispatch is added.

Focused fixtures exercise priority independence, unverified probes, adverse and favorable conclusion holds, scope mismatches, historical boundaries, and reviewed-but-unresolved cases. Mounted product UI, diagram rendering and exports still require integration verification.

## Verified backend closeout

[#8477](https://github.com/joefrancisGA/ArchLucid/pull/8477) delivered the scoped report, queue handoff and review policy. Its recorded analyzer-enabled Application and Host Composition Release builds succeeded, with 78 focused tests passing on revision `9abc6260f6f5c4846667e5c7d085949abc1242d8`.

[#9080](https://github.com/joefrancisGA/ArchLucid/pull/9080) retained the disposable SQL regression. The [hosted focused run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47155284753/job/144427503798) verified one passing test and zero skips on revision `9813d9410990cad77c2d3e8eed9ae0dd45817cbc`. Only a citation linked to the exact scoped case was accepted. Blank rationale, another case, another project, and an attempt to promote the disposition to verified support were rejected. The accepted `expert_judgment` and `unresolved` entries preserved the reviewer, citation and rationale in append-only history. The case remained triaged with no deterministic proof, impact revalidation or verified coverage gain.

At master revision `8ba21b5f55d63228c1511f156f9c61e31add637f` the retained test blob matches the tested source. The repository, review policy and SQL used by that case did not change between the product source used by the proof and this closeout revision. This closes the delivered backend slice only. It does not claim mounted product route or browser coverage, live customer adjudication, production notifications, or that diagrams and exports consume the projection.

## Architecture review disclosure and report

The scoped Architecture review can display both recorded observations and their source, evidence reference, and provenance in **Finding coverage and curation**. Its plain-text download uses the same scoped projection and carries the same no-conclusion qualification and read-only next step. The view does not choose a winning assertion or change the stored checklist, score, review status, or seal.

The buyer summary remains unchanged. On the deferred findings surface, a recorded unresolved conflict can hydrate only the structured contradiction rows from the existing authenticated run-detail endpoint, with the run ID and project checked against the loaded review and effective scope. Missing or denied detail and older notes without structured references do not imply resolution. The mounted React regression uses a synthetic scoped detail. This does not verify live generation, SecureNow rendering, diagram integration, or customer adjudication.
