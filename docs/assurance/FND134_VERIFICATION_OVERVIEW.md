> **Scope:** Engineering verification of the delivered FND-134 temporal read and export slice, including its remaining release evidence and scope limits.

# FND-134 temporal evidence verification

An unresolved temporal hold cannot establish either the presence or the absence of a condition. The parent remains open. This overview does not grant release approval or convert local fixtures into current product evidence.

## Implementation boundary

- The mounted test pins a manifest to its original finding snapshot, then creates a newer snapshot with inverted holds and an extra finding. It checks findings keyset, CSV, both detail routes including the metadata-only projection, an unaffected control, and denial from another project. Detail now reads the pinned relational record and uses that record for its child text and evidence. The enlarged test reproduced a missing `incompatible` hold on the uncorrected inspection query.
- Decision Register evidence reads match the decision's own manifest, run, and findings snapshot within the authorized scope. Historical confidence and citations are unchanged. A pinned hold is reported as `held`. No hold is not proof of valid timing. The optional export enrichment requires a matching run, manifest and findings snapshot and excludes held citations, including in aggregate support counts.
- A SecureNow path report identifies a scoped inventory path and its recorded rank. It does not attest the timing of an authority finding. Operational finding IDs and ingested source IDs are not authority finding IDs. The existing audit-to-architecture link names a run and golden manifest, but it does not identify a particular path and authority finding in that manifest. The report and UI explicitly disclose `not-verified`; no new inferred join, positive temporal claim, or path-rank calculation was introduced. To close the binding, identify an approved producer of a retained link that binds project, inventory snapshot, canonical path ID and fingerprint, authority run, sealed manifest, findings snapshot and exact finding ID. Verify the link and all read authorizations before looking up or claiming a hold. Exercise missing, conflicting, stale, foreign-project and superseded links. No current link producer was established by this slice.

## Retained local result

The [mounted inspection and governance receipt](evidence/fnd134/mounted-inspection-governance-receipt.json) records one executed and passing case, without skips, on fresh disposable SQL. It includes the prior failing inspection result as a negative control. The UI suites for Decision Register serialization and remediation-factory path presentation ran 26 tests, all passing. The [focused .NET receipt](evidence/fnd134/focused-coverage-receipt.json) records 32 passes across the missing CSV, inspection, graph/export and bulk keyset case families and the related path-report and historical-correction controls. The local test project built with warnings as errors and optional test analyzers off to fit memory. These are not OpenAPI or hosted certifications.

## Hosted evidence reconciliation

| Scope | Observed outcome | Remaining hosted follow-up |
| --- | --- | --- |
| [CSV and authority export](https://github.com/joefrancisGA/ArchLucid/actions/runs/47382055886/job/145212536035) | Test project failed compilation; no artifact. | If hosted evidence is required, rerun the exact named .NET cases on the corrected revision. |
| [Inspection](https://github.com/joefrancisGA/ArchLucid/actions/runs/47370563497/job/145172005745) and [UI presentation](https://github.com/joefrancisGA/ArchLucid/actions/runs/47370563497/job/145172006125) | .NET compilation failed; UI logs show nine cases passed in three test files. No downloadable artifact. | Rerun only the missing .NET evidence, not the passing UI witness unless affected source changes. |
| [Graph and export](https://github.com/joefrancisGA/ArchLucid/actions/runs/47372616953/job/145179234838) | Test project failed compilation; no artifact. | Rerun only the named graph/export cases if hosted evidence is required. |
| [Bulk keysets](https://github.com/joefrancisGA/ArchLucid/actions/runs/47376501327/job/145192904364) and [browser exports](https://github.com/joefrancisGA/ArchLucid/actions/runs/47376501327/job/145192903955) | .NET compilation failed; browser-export logs show 28 cases passed in four test files. No downloadable artifact. | Rerun only the missing .NET evidence, not the passing browser witness unless affected source changes. |
| [Mounted SQL/HTTP](https://github.com/joefrancisGA/ArchLucid/actions/runs/47417467686/job/145336899986) | Build failed and the mounted test was skipped; no artifact. | Replace only after the shared test compile corrections land. Check the exact test name, count and no skips. |

The build failures involved `Fnd129SecureNowPostureSqlReplayTests`; some also involved `TemporalPathConclusionReviewTests` and `EvidenceContradictionReporterTests`. The [shared fixes](https://github.com/joefrancisGA/ArchLucid/commit/bd70f000dd753e00ec7d52b8517142e7bf44109d) are a dependency, not a hosted FND-134 receipt. Do not rerun historical SHAs to repair their missing proof. Generated OpenAPI and client evidence still belongs on an owner-started build; include the inspection, findings keyset, Decision Register, and path report surfaces.

## Real evidence and correction acceptance

Use an approved project for each product and retain only scoped IDs, hashes, outcome summaries and approved redactions. Do not create a human disposition or mutate an environment for this checklist without an authorized human operator and an approved scope.

1. Record the exact source capture interval and evidence identity, original project and finding/path IDs, and sealed manifest or retained receipt digests. Include expected coverage and a foreign-scope negative control. Identify dependencies and sources that are not covered.
2. Record which authorized reviewer saw the uncertainty and what was held or routed. Preserve identity and scope in the audit record; a judgment, acknowledgement or waiver is not evidence that the observations overlapped.
3. When a correction is approved, capture a separately sealed successor, the original and successor digests and the explicit supersession relation. Reopen the original by exact pin and check that its confidence, citations, timing hold and bytes are unchanged. Separately verify the newest approved record. Unknown or missing approval does not grant successor authority.
4. Check the applicable read surfaces and exports for both products with the original, successor and wrong-project inputs. Mark each receipt as local or hosted synthetic, staged real source, or authorized production real source. Record any failed step without substituting newer or out-of-scope evidence.

## Integration workspace rerun

The December 4, 2026 local Release build re-ran the named `Mounted_findings_and_csv_use_the_pinned_sql_temporal_hold` and FND-118 authenticated coverage cases on disposable SQL Server: one pass each, no skips. The two relevant UI suites passed all 26 cases and the UI typecheck passed. The canonical v1 and buyer snapshots matched after regeneration. The generated response properties are additive and optional, with no route changes. This is local synthetic evidence for the staged implementation and fixtures, not a hosted or release-candidate receipt, not separately sealed successor evidence, and not permission to draw conclusions from a temporal hold.
