> **Scope:** Resource-level execution coverage for the initial FND-103 Authority and SecureNow Azure slice, and the sanitized gap signal fed into existing FND-077 coverage summaries. This does not establish customer environments, all engines, or all resource dimensions are covered.

# FND-104 resource analysis coverage

The registry declares what the deployed engine could check. FND-104 joins that declaration against each discovered resource and its actual execution proof. The join requires the authorized project and snapshot (or scoped Authority inventory package), evidence fingerprint, resource identity, dimension, engine revision, deployment module, and input projection. An empty findings list or a succeeded engine stage is not a resource receipt.

| Result | Rule |
| --- | --- |
| Evaluated with or without findings | Matching completed receipt with qualified evidence and a known nonnegative result count. |
| Partial | A recorded permission, input, collection, or execution gap, including explicitly missing required evidence. |
| Failed | Matching failed or timed-out execution. Existing failing required stages remain finalization blockers independently of this projection. |
| Unsupported | Known engine version and input shape have no declared check for that discovered type in the pilot. Keep the identity, not a made-up type or check. |
| Not applicable | An explicit verified applicability predicate did not match. |
| Unknown | Missing or skipped execution, incompatible input or engine identity, unresolved applicability, inconclusive evidence, or ambiguous identity/receipt. |

The Authority baseline records a receipt inside its existing classifier iteration. It requires an exact resource ID, the existing effective policy rule, and an explicit usable property in the pinned extractor record. Findings produced for unknown properties do not promote them to evaluated. Authority covers only the supplied scoped inventory artifact, not uncollected Azure resources. Existing held-inventory checks continue to participate, and the findings snapshot records an additive gap flag. Full and lightweight snapshot readers carry that flag. Old snapshot JSON is not rewritten.

SecureNow records resource visits from the existing drift analysis over scoped inventory. Unvisited rows stay unknown. An observed public setting with unknown comparison contexts cannot exclude drift just because one state is public. The existing evidence resolver and comparison logic remain authoritative. The inventory's original types, properties and relationships are not removed or altered. A partial inventory can contain verified individual results without supporting a whole-scope absence claim.

The existing scoped and versioned SecureNow stage checkpoint and dependency receipt carry the gap signal and its engine-module identity. A legacy or differently built checkpoint cannot be promoted to verified resource coverage. Existing stage thresholds, recovery admission and side-effect policy are unchanged. Reports use verified receipts only. Neither producer adds new Azure collection calls, persists raw per-resource evidence into finalization, or changes a recommendation, finding, or approval.

## Verification

The independent cases in `ResourceAnalysisCoverageTests` specify when a resource can or cannot support a zero-findings assertion. They include partial collection, permission gaps, unsupported types, version drift, explicit exclusions, wrong scope, stale pins, duplicate receipts, timeout, and engine failure. Real classifier/analyzer hooks are tested alongside an Authority emit/serialization/finalization negative and a SecureNow successful-stage-with-gap negative. The workflow requires this suite and the existing engine and coverage regression suites to pass. No full master build is dispatched by this workflow.

Per-resource cells are internal results. FND-105 owns their downstream presentation and any full historical resource-coverage artifact beyond the current bounded rollup. The status meanings extend [FND-077](../library/FND077_ANALYSIS_COVERAGE_HONESTY.md) and consume [FND-103](FND103_ANALYTICAL_CAPABILITY_REGISTRY.md).
