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

This first adoption slice included provider-quality transition audit and attack-path
JSON export. The later additions below extend the supported deterministic receipts
to more reports, sealed evidence and audit. Other verification methods remain outside
this verified slice.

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

## Common versioned record and additional production surfaces

The shared `FindingVerificationProvenance` schema identifies the subject (source
finding, SecureNow path, or assessment evidence row), source and inventory snapshot,
scope, outcome, collection window, exact property/value, verifier version and
limitations. Method and independence are separate classifications. The current
production projection emits independent deterministic observations and explicit
untestable or human-review-required path states. The taxonomy accommodates self
checks, independent model assessments and human adjudication, but missing producer
identity or provenance is not inferred from text, agreement, disposition or score.
No new adjudication workflow is introduced.

- ArchLucid report creation, lookup, Markdown and DOCX use the same projection of the
  exact sealed source finding. The independent source observation is separate from the
  later report verdict. Public network access, minimum TLS and Shared Key receipts are
  supported. Evidence from a different finding, seal, tenant or bound inventory snapshot
  is not substituted. A capture window is validated relative to its historical source
  timestamp when available, never relative to export time.
- SecureNow inline and downloaded path reports expose the same optional normalized record.
  When a scoped path decision is persisted, a separate informational audit event records
  that decision and its explanation ID even without a provider-quality transition. The
  existing bounded durable audit retry is used. Neither provider-quarantine decisions
  nor path or finding authority are affected. Raw model text is not included.
- New assessment snapshots seal the three supported inventory receipt types when
  attributable, within the budget of eight distinct candidate resources per assessment
  (no more than 24 scoped setting reads). A ZIP embeds only those pinned, item-hash-checked
  receipts in `Verification-Provenance.json`, which is itself included in
  `Evidence-Hashes.json`. Export never rereads inventory. The new optional column changes
  neither historical item hashes nor packages without receipts. The rollback refuses to
  delete receipts once they are part of any stored evidence seal.

The existing focused workflow verifies API/download and finding report projection,
the ZIP/hash and historical compatibility cases, and requires four named disposable
SQL cases to execute and pass without skips. HTTP contract refresh regenerates the
optional wire fields in the OpenAPI baseline and clients. No live deployment or
customer contact is required for these checks.

## Verified closeout and open scope

The delivered deterministic Azure inventory provenance scope is closed. The
[focused hosted run 46857317894](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894) tested checkout
`282a454e27cadd447a5f9af1ea6ea64f54a17258`. Its report projection, authenticated
report/download and disposable-SQL jobs all passed. The report job ran 78 tests.
The [SQL TRX receipt](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894/artifacts/15591562371) records all four required
passing cases, including sealed-assessment project isolation. The
[authenticated report/download TRX receipt](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894/artifacts/15592816990)
records 19 passes. Both ZIP digests and exact passing case sets were checked
against the hosted evidence and case selector. The two artifacts and digests
are also pinned in the [FND-070 verification record](FND070_EXECUTABLE_FALSIFICATION.md#verified-closeout).

The scoped implementation and verification rules were unchanged at closeout.
The authenticated download test file only added a separate empty-report coverage
test. The three named receipt cases were unchanged. OpenAPI and generated client
snapshots carry the optional provenance field.

Additional verification producers beyond deterministic inventory receipts were
engineering-closed under **FND-180** ([engineering closeout](../assurance/FND180_ENGINEERING_CLOSEOUT.md)).
A representable method is not evidence that it ran. Live human adjudication stays on
[G-ASSURANCE-06](../go-to-market/GTM_BACKLOG.md); authorized independent-model production
and public join stay on **G-ASSURANCE-47**; Arc boundary receipts stay on **G-OPS-30**.
This does not attest live Azure or historical records without receipts.
