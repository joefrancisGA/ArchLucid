> **Scope:** Contributor and operator reference for draft Authority finding conflict adjudication.

# FND-067 pre-seal finding conflict review

Queued SQL Authority runs can pause after checkpointing a review draft. Apply tenant migration 443 before enabling both `AnalysisExecution:EnableDurableAuthorityRecovery` and `AnalysisExecution:EnablePreSealFindingConflictReview`. The review flag defaults off. Upgrade all API and worker replicas before enabling it and drain active drafts before disabling or downgrading. The pause occurs before claiming the publication stage. It does not issue a new execution budget, add retry attempts, or allow the original admission deadline to be exceeded. Inline runs retain their existing atomic boundary.

1. An Authority executor in the run's exact tenant, workspace and project can retrieve original review fields with `GET /v1/governance/runs/{runId}/pre-seal-finding-conflicts`. Each reviewable record returns a conflict ID, candidate source evidence and an evidence revision.
2. After comparing the candidates, the reviewer with a delegated user identity can select the retained finding with `POST /v1/governance/runs/{runId}/pre-seal-finding-conflicts/{conflictId}/accept-primary`. Provide the returned `evidenceRevision` and a `rationale` (up to 1,000 characters). The scoped append-only audit receipt identifies the actor, reviewed revision and retained finding. Only an acceptance of this exact revision counts.
3. Use the existing run execute operation to resume. It reuses the original retained queue input for the exact scoped run and checks it against the saved checkpoint fingerprints. A missing, ambiguous, invalid, or mismatched input blocks resume. Publication verifies that the checkpoint is current and saves the first authoritative findings snapshot and freezes its semantic support overlays in the same transaction. The separate draft does not consume the unique authoritative findings slot for the graph. Unrelated engine failures still pass through the existing coverage gate and can prevent sealing.

A normal review pause acknowledges the background delivery and retains its original payload. It is not a retry, a dead-letter, or a failed run. An early execute returns HTTP 409 and leaves run state unchanged. Approval alone never resumes background publication, including after worker replacement or delivery replay. Only a separate authorized execute may resume, and execution uses the existing admission deadline.

This route cannot promote a withheld alternate. If an alternate should win, a run must be generated with that source as the authoritative finding through normal validation. Missing original review evidence, an unverified audit receipt, a stale revision, or a sealed run does not grant pre-seal approval. Historical merge rows are not eligible retroactively.

The two review routes are an opt-in operator preview and are not advertised in the public OpenAPI contract.


## Operator verification and rollout

- The existing finalize-readiness response exposes a scoped `authority_preseal_review_pending` block for a verified unsealed draft checkpoint. This status-only response is blocked for finalize and shows “Awaiting review or explicit resume” without loading or returning candidate evidence. A failed or completed run does not receive that label. The standalone checklist, simulation, and mutation guards are unchanged.
- The worker emits `awaiting_preseal_review` as an expected state transition. Count that separately from processor backoff and outbox dead-letter signals. The SQL regression checks the work row is acknowledged without a dead-letter or an additional retry, and separately checks genuine engine failure still prevents publication.
- Finish outstanding drafts on the old binary before upgrading replicas. Recovery binds the checkpoint to the pipeline assembly MVID as well as its input. A different binary can reject resume even when its JSON input is unchanged. If a draft cannot be drained, retain its evidence and receipt. Do not rewrite the checkpoint or replay an approval on a new run. An incompatible build fingerprint is a verification case, not a tested rolling upgrade.
- The hosted worker regression stops the old worker between draft commit and acknowledgement, expires only the abandoned fixture lease, and starts a fresh hosted worker on the same database. It also checks that concurrent approved executes leave one authoritative snapshot and manifest. The focused API SQL workflow runs this regression for relevant PR changes.
