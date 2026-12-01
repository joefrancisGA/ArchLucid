# FND-071 first adoption slice — scoped Azure inventory verification

The production inventory verifier produces a structured observation for the explicit
publicNetworkAccess setting after scope, snapshot freshness and resource checks. Both
product paths now use the same scope-checked provenance projection. It recognizes
the versioned deterministic verifier, identifies the snapshot and resource row,
preserves the capture date and age policy, and states that the check neither proves
reachability nor establishes current configuration.

- ArchLucid keeps the existing structured finding property. Markdown and DOCX show
  the observation only for a verified source finding, and do not elevate omitted,
  malformed, out-of-scope or non-deterministic records.
- SecureNow stores the existing structured falsification record alongside an explanation.
  Its JSON contains the outcome, coverage and any attributable inventory observation.
  Scoped reads bind the record to the path's tenant, workspace, project and snapshot.
  Legacy or malformed observations stay unknown. Provider quality events retain the
  existing labels and explanation ID link. SecureNow provider-quality transition
  audit events also carry that same structured record when its scope and outcome
  match the adjudication. This neither adds audit events for non-transitions nor
  changes quality decisions. Rejection text remains bounded.
- The SecureNow attack path report carries the latest recorded observation for each
  reported vulnerable path, with its source explanation and recorded time. Missing,
  legacy or unreadable latest records are unknown; the report does not search history
  for an older supported claim. Neither the observation nor its omission changes the
  path verdict. The SQL retrieval is bounded in batches of path IDs.
- The same report can be downloaded as JSON with
  `GET /v1/operational-security/paths/report?snapshotId=<snapshot-id>&download=true`.
  The attachment uses the same authorized snapshot query and report JSON contract,
  preserves recorded/unknown outcomes, and is not a sealed assessment evidence ZIP.
- No historical rows are rewritten and no external probes are introduced.

FND-071 remains partial. Provider-quality transition audit and attack-path report
JSON export are in this slice. Other exports and broader durable audit propagation
still need production integration. Other verification modes and claim families
remain outside this slice.

New audit evidence snapshots can store one deterministic public-network
observation in the existing hash-bound inventory evidence summary. The collection
path uses the same project-scoped verifier with at most eight eligible resource
lookups per collection. The resulting snapshot-bound ZIP includes the stored
summary, including source row, scope, capture timestamp, and coverage limits.
Missing, redacted, ambiguous, stale, unrecognized or out-of-scope inputs add no
receipt and do not change the rest of the assessment's evidence or decisions.
Export never consults live inventory to upgrade a historical snapshot.


The SecureNow JSON report now also carries a separate `storageSharedKeyAccess`
receipt for an observed Shared Key setting. It retains the verifier version,
snapshot, capture time, resource row, tenant/workspace/project scope, property,
and freshness limit. Receipt types are exclusive. A scope or outcome mismatch
is omitted. An untestable result carries no observation and is not promoted to
a verified fact. The existing public-network receipt remains unchanged.
