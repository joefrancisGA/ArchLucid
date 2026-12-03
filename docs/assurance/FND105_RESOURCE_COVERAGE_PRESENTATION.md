> **Scope:** Contributor guidance for the first Azure coverage presentation slice across Authority and SecureNow. It does not assert complete coverage of customer environments.

# FND-105 resource coverage presentation

Coverage and findings are different. The resource and security-dimension rows come from the FND-104 evaluator, not from a successful stage flag, a diagram, or absence of findings. Positive findings survive incomplete coverage. Only the recorded evidence and applicable scope are represented.

| Surface | Source and behavior |
| --- | --- |
| Authority run, buyer assessment and career exports | The same projection is carried through the existing sealed findings snapshot and both standard and lightweight read projections. Existing historical JSON remains unchanged. |
| SecureNow assessment, diagram and report JSON download | The report and diagram use the same scoped recovery receipt and validate the stored snapshot, build, and path witness. Detailed JSON is bound by a content digest under the existing tenant artifact store. Missing, incompatible or unrestorable evidence does not establish a clean result. |
| Azure inventory diagram | Unrecognized extractor types remain generic resources with their observed names and provider types. Observed edges are retained; missing topology and observed absence are separate. Diagram-render relevance filters still apply and are not a coverage denominator. |

Counts cover every assessed resource/dimension cell in the recorded Azure slice. Presentation retains up to 250 rows, prioritizing gaps and positive findings, and reports the exact omitted row count. A missing detail is expressly unverified. The evidence reference is the pinned inventory package or snapshot ID, never raw property values, credentials, or a blob address. A scoped, historical absence statement applies only to its original evaluated scope.

The FND-104 evaluator continues to determine coverage. No new Azure collection or remediation calls, authorization change, finalization rule, historical rewrite, or engineering escalation is introduced. FND-106 owns engineering notifications, triage and coverage expansion.

## Verified engineering closeout

The [shipped presentation slice](https://github.com/joefrancisGA/ArchLucid/pull/8434) was verified with [seven focused Release presentation tests](https://github.com/joefrancisGA/ArchLucid/actions/runs/47070163234/job/144127224419), with no skips. A snapshot with zero findings and an unsupported resource did not establish absence in the Authority Markdown export or in the SecureNow report object and its serialized JSON. The same run covered scoped SecureNow artifact validation and the inventory diagram's observed-edge and unavailable-topology behavior. The original delivery PR also recorded six focused UI tests, including disclosure accessibility.

The [SQL follow-up](https://github.com/joefrancisGA/ArchLucid/pull/9025) accepts both persisted and legacy JSON casing in the lightweight reader. [Disposable SQL](https://github.com/joefrancisGA/ArchLucid/actions/runs/47118957283/artifacts/15726174817) exercised seven passing cases, with no skips, on product/test revision `1a7361a22b6696ae755a7148552c7580cc583123`. Repository saves round-tripped both coverage fields through full and lightweight scoped reads, with and without relational findings. The run also verified legacy camelCase, wrong-project denial, and unchanged persisted JSON. The focused persistence Release build completed with zero warnings or errors.

This closes the first Azure presentation and persistence slice, not exhaustive provider coverage, deployed customer validation, or FND-106 escalation.
