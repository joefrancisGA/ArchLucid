# Temporal evidence decisions
The typed temporal assessment evaluates already authorized observations in one project snapshot. Collection or ingestion timestamps by themselves never establish continuity. The assessment requires a supported common half-open effective interval, shrunk for clock uncertainty. Missing, ambiguous or foreign observations do not support a conclusion.
The read-only recollection planner returns exact affected requirements, stops at the supplied attempt/time budget and does not collect data. A conclusive unsealed finding explicitly marked with an unresolved temporal hold is rejected by the existing shared finalize-readiness and commit evidence validator. The marker never grants readiness or removes an existing hold. This does not retrofit the evidence producer to legacy runs or prove content that lacks an independently verified time window. No change to default behavior for untouched findings.

## FND-131 retained-path slice

The internal path adapter binds the existing retained intended-reachability path, exact project snapshot, every hop's evidence reference, and additional required assertions to the same assessment. The authorized input producer must attest completeness for inherited controls, resource lifetime, and negative dependencies. A missing or substituted receipt, incomplete manifest, or unsupported path kind stays unknown. The intersection is a temporal compatibility result, not observed connectivity, independent authorization, or permission to promote. A known incompatibility can be passed to the existing monotonic hold. No production caller is added, and no ordering or feasibility is inferred for sequential paths.

The retained-path review adapter loads the exact path and hops through the existing scoped repository and rechecks the active project before and after the authorized evidence read. It applies the same monotonic hold to a candidate conclusion. No old findings are rewritten. The evidence callback must authenticate a source that covers inherited controls and resource lifetime. The existing inventory hop references and capture times alone cannot populate it. No live producer, collection, API, or automatic finalization hook is enabled by the adapter. The focused workflow can run against the temporal-path review branch while the prerequisite is under review.

## FND-134 decision-grade CSV slice

The committed findings CSV is a read-only derivative. It honors an explicit temporal hold on a finding in the exact authorized, manifest-pinned snapshot, before selecting a representation for export. This also withholds an otherwise independently verified agent row with the same finding identity. Missing and incompatible evidence, including an unrecognized stored hold value, cannot silently appear as a decision-grade finding in this export. Findings with no hold retain the previous export path. The CSV retains its columns and adds a reviewer note only when it withholds decision-grade content for timing. The note does not establish absence of exposure.

The existing sealed snapshot and receipt admission rules are unchanged, and no finding, source receipt, or sealed bytes are rewritten. This slice does not change the inspection API, UI, graph, other exports, or the production evidence producers. Those consumers need the same uncertainty propagated explicitly before FND-134 is closed.

## FND-134 finding inspection slice and FND-135 surface fixture

Both finding inspection projections read the marker only from the exact scoped relational finding record (or its authorized in-memory counterpart). The API adds an optional hold value. Missing information and unsupported timing cannot be presented as verified, and the API does not emit a positive trust label on a held finding. Both the finding detail and evidence trace views replace their conclusion presentation with an insufficient-evidence state. Authorized stored references are still available under a disclosure for human review. An omitted marker does not constitute positive temporal evidence.

The independently specified FND-135 fixture under `tests/assurance/fnd135/finding-conclusion-surfaces.json` covers incompatible intervals, missing evidence, an unsupported marker and the unaffected legacy case. The .NET test checks the actual in-memory inspect reader, response wire projection and CSV stage. The UI test uses the same fixture through the inspect adapter. This fixture is not a live collector or production receipt, and does not replace a SQL or mounted HTTP check. Graph, other exports, and production evidence producers remain outside this slice.

## Graph and decision-grade output follow-up

The review provenance graph reads the run's exact scoped findings snapshot. Held finding nodes retain their lineage and registered identifiers, but their labels and metadata mark the conclusion as requiring review. An unavailable referenced snapshot cannot produce an unrestricted graph. The native ITSM write and inspect-based work-item copy refuse held findings before delivery or copying. The career Markdown semantic-support stamp keeps held rows out of its decision-grade counts and explains the omission. No original record is rewritten.

The separate SecureNow snapshot path report lacks an established binding from its operational path IDs to these authority finding holds. Bulk browser exports and other report formats need their own verified mapping before they can claim this coverage.

## FND-134 bulk browser review exports

Review and quick-decision toolbars reconcile decision-grade CSV and JSON against the existing authorized findings keyset, once per page. The response ties all rows to the exact snapshot and reads the stored marker in the existing select; neither payload hydration nor a per-finding inspect request is needed. Holds or unmatched rows cannot produce a decision-grade export row. A missing projection, wrong run or snapshot, or incomplete pagination blocks the download. Existing checklist and unclassified omissions remain separate. The cross-review governance export is not part of this run-scoped slice.

## FND-134 and FND-135 implementation closeout

**2026-12-04.** The delivered slices below are closed for implementation on `master` (`19bf12beac66ab56dba1266f00966378aef565d2`). The parent items remain open only for the outstanding verification and coverage listed here. A merged change, a synthetic result, or a passing source-level test is not a product or release receipt.

| Item | Delivered | Evidence reviewed |
| --- | --- | --- |
| FND-134 | The shared readiness/commit validator rejects conclusive findings with an unresolved temporal hold ([#9264](https://github.com/joefrancisGA/ArchLucid/pull/9264)). Decision-grade CSV, finding inspection and evidence trace, provenance, native ITSM and work-item copy, Markdown support counts, and run-scoped review and quick-decision bulk CSV/JSON now honor the applicable hold ([#9357](https://github.com/joefrancisGA/ArchLucid/pull/9357), [#9360](https://github.com/joefrancisGA/ArchLucid/pull/9360), [#9372](https://github.com/joefrancisGA/ArchLucid/pull/9372), [#9379](https://github.com/joefrancisGA/ArchLucid/pull/9379)). | Retained local TRX records eight inspection cases (including six CSV regressions and one SQL query-shape case), seven provenance/export cases (three temporal), and three bulk keyset cases. All 18 passed with no skips. The merged PRs also record nine local UI inspection and 28 local bulk browser cases. These are focused local results, not mounted SQL/HTTP proof. |
| FND-135 | The independent reference checks never-coexisting paths, brief genuine overlaps, and delivery gaps and replay ([#8534](https://github.com/joefrancisGA/ArchLucid/pull/8534)). The application case rejects finalization of a phantom path without holding the unaffected control ([#9349](https://github.com/joefrancisGA/ArchLucid/pull/9349)). Shared surface cases and bounded recollection, foreign-snapshot and native-connector negative controls landed with #9360 and #9372. | All 15 [offline reference cases](FND135_TEMPORAL_COHERENCE.md) passed locally using the master-matching suite and reference sources. The [original hosted Python job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46295534529/job/141448542640) executed its 13-case version on the PR merge ref. #9349 records a 36-case combined local focused run, with no skips, not a hosted or live-source receipt. |

The FND-134 mounted findings keyset and CSV slice also passed locally on a fresh SQL Server 2022 Developer catalog built from clean `master` (`af0489c2`) with the two test-only changes at [`3b6473b2`](https://github.com/joefrancisGA/ArchLucid/commit/3b6473b296c0db755a593c66eaead8af554380ac). The one named test passed with no skips. Against a newer snapshot with inverted holds, the real HTTP keyset returned the exact manifest-pinned hold, the CSV withheld the held row and kept the unaffected row, and a sibling project received 404 for both routes. See the [local test receipt](evidence/fnd134/af0489c2/mounted-sql-http-receipt.json). This closes the local mounted keyset and CSV check, not inspection detail, hosted verification, or OpenAPI/client evidence.

**FND-134 still open.** Remaining verification/coverage:

- [ ] Read the actual exact-head artifacts for CSV (ten cases): https://github.com/joefrancisGA/ArchLucid/actions/runs/47382055886
- [ ] Read the actual exact-head artifacts for inspection and presentation (seven application cases, one SQL query-shape case and focused UI): https://github.com/joefrancisGA/ArchLucid/actions/runs/47370563497
- [ ] Read the actual exact-head artifacts for graph and export (three named cases): https://github.com/joefrancisGA/ArchLucid/actions/runs/47372616953
- [ ] Read the actual exact-head artifacts for bulk keyset and browser export (three .NET cases and focused UI): https://github.com/joefrancisGA/ArchLucid/actions/runs/47376501327
- [ ] Resolve missing closeout evidence: no artifacts were available for these four runs at closeout.
- [x] Verify the mounted findings keyset and CSV against fresh scoped SQL and real HTTP on pinned `master`.
- [ ] Read the exact-head [hosted mounted result](https://github.com/joefrancisGA/ArchLucid/actions/runs/47417467686) once available.
- [ ] Obtain mounted SQL/HTTP proof for the inspection detail endpoint and the normal generated OpenAPI/client evidence for inspection and bulk API shapes.
- [ ] Establish a verified binding between the operational SecureNow path report’s operational path IDs and these authority finding holds.
- [ ] Establish a verified binding for the cross-review governance export to these holds. The separate cross-review Decision Register CSV/JSON is a historical record. It labels its temporal evidence status as not verified, preserves original confidence and citations, and omits positive semantic-support enrichment for explicitly held findings in supplied context. It does not substitute a current snapshot for the original record. A verified binding is still needed before this export can claim decision-grade evidence.
- [ ] Verify production evidence producers, consequential human review, and correction/supersession with real evidence across products.

The covered projections do not change historical sealed records.

**FND-135 still open.** Read the exact-head [application finalization proof](https://github.com/joefrancisGA/ArchLucid/actions/runs/47375155309) and the shared-surface runs above. Obtain pinned, independent full and incremental product receipts for ArchLucid and SecureNow. Extend coverage to sequential prerequisites, distributed collection skew, rapid deployments, maintenance windows, and broader product fallback and nonconvergence. Document detection latency and false verified or missed findings against those reviewed timelines. No product receipts or release authorization are implied by the offline suite.
