> **Scope:** Verification and runtime coverage for already-recorded finding merge conflicts. This is not an assertion that all conflicting evidence sources are detected or reconciled.

# FND-116 — evidence conflict authority hold

Baseline: `9dbd9a9c9721c2734060598074be746e8f7cde34`.

## Observed defect

The finding merge emits a triage row and an engine failure but also retains a deterministic display member. The old authority coverage projection used failure categories and could claim complete coverage after a historical JSON round-trip containing only the triage row. This was reproduced for both a low-severity Cost row and a muted, approved Security row. The display member, severity, review status and list order are not evidence authority.

This increment reuses the recorded merge evidence and authority coverage evaluator. An unresolved triage marker (including checklist projections) or companion merge failure blocks decision rules, direct commit, manifest sealing and Working career export. Finalize readiness and the API/UI coverage projections expose the same reason. Historical bytes remain unchanged. A prior `KeepBoth` action or missing/unknown receipt is still unresolved. A workflow decision that selects an available member can clear its own hold through the existing scoped governance operation. Selecting a missing alternate does not silently accept the primary. Resolving one conflict cannot clear another.

## Coverage and remaining work

| Task | Evidence in this increment | Remaining |
| --- | --- | --- |
| Runtime audit and gates | Traced the ADR 0063 merge, rule engine and pipeline, commit materialization and integrity validator, readiness, SQL and legacy sealing, and Working career export. | Verify deployed host routes and end-to-end release wiring. This is not independent review of the live product. |
| Independently expected positive and negative fixtures | Both assertion directions in a SecureNow synthetic Azure world, engine input reordered, low and critical priorities, muted and approved triage, and already-recorded conflicting members. | These fixtures exercise a shared gate, not a product-wide SecureNow detector or a live provider probe. |
| Stale, equal authority, inheritance, eventual consistency and deterministic probes | The shared hold does not infer truth from a recorded conflict or grant it from severity. | Property-specific precedence, typed assertion normalization, effective-state reconciliation and bounded independent provider probes need canonical inputs from FND-112–115; a selected display member is not a substitute. |
| Human review, history and cross-surface parity | Scoped adjudication negative controls, historical snapshot round-trip, shared API/UI coverage reason and named export hold. | Full offline historical replay using sealed inputs and mounted cross-product API/UI/export scenarios still need verification. No records were rewritten. |
| Promotion | Focused negative controls reproduce the prior projection defect. | Full governed release-path verification and appropriate independent review must precede FND-116 closure. |

This change does not introduce a new property-authority registry, customer mutation, control-plane acquisition, or any provider calls. It preserves existing DTO shapes and uses the established conflict response on an unavailable or nonresolving governance action.

## Azure Storage capture lifecycle

For one scoped `AllowBlobPublicAccess` capture, two explicit opposing values for the same account are unresolved. A finding-merge approval selects a finding member. It does not adjudicate the property observations pinned in the extractor package. The effective-state reconciler likewise returns a scoped analysis result and does not write a resolution back to that package or the run holding it. There is no supported same-capture positive adjudication path for this marker. Do not clear the hold by editing SQL, replacing the package, or treating a new capture as approval of the old one.

The focused SQL test uses the extractor upload, actual SQL materialization, SecureNow diagram preview and downloaded report, and Authority finalization and DOCX routes. It pairs the disputed capture with a separately uploaded, consistent capture on a newly pinned run. The positive control verifies the seal and re-reads its committed artifact inventory. The first package remains downloadable byte-for-byte and its two SQL observations and ingest audit event remain intact. Component controls cover a direct commit attempt with a storage-only marker and an accepted but unrelated finding-merge decision.

Success for the new run does not make the earlier run authoritative or establish that the storage account is secure. Same-capture evidence-backed resolution and full historical engine replay after such a resolution remain open, as do browser rendering and live-provider verification. No customer capture is used.
