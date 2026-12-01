# December 1 golden cohort investigation — gc-001

The hosted run stopped at create, before comparing fingerprints. After the
run-header ownership fix in [PR #8708](https://github.com/joefrancisGA/ArchLucid/pull/8708),
a disposable SQL run reached the comparison. The lock file was not changed.

## Manifest fingerprint

The probe captured the canonical UTF-8 Hasher B input immediately before
SHA-256 on the November 2 runtime (`eba31e39d`) and on the December Authority
path with the ownership fix. The November bytes reproduce the current
`gc-001` lock exactly. This does not imply that the November checkout's
then-current lock file matched the replay.

| Probe | SHA-256 |
| --- | --- |
| November input / current lock | `b2a9dea2a637ec6b67b4b801ca1c171b971c12fb0476ce65eb2145142e8722b9` |
| December input | `79c97bd2c99d98645437f025c60cb399808b6ad8586599c914806a8f5dbd42b4` |
| December with only historical topology restored | `09172ef1348594f2d17f4d80588d21f51b7b5ae4599d6aae5f29e7c400a97f6f` |
| December with only historical inventory restored | `3eed58c7367dc485ece510cab73e1b0aa821c1fb6c38eaf55a2a422011ae2aaf` |
| December with both historical groups restored | `b2a9dea2a637ec6b67b4b801ca1c171b971c12fb0476ce65eb2145142e8722b9` |

The first changed field was `services`. December had no services or
datastores where November projected the RAG services and a SQL metadata
store. The other changed field group was `committedArtifactInventory`,
including producer labels moving from `ManifestFinalizationService` to
`AuthorityPipelineArtifactsStage`. System name, relationships, governance,
manifest metadata and create-time pins did not differ. Restoring the two
groups was an in-memory diagnostic, not a proposed compatibility shim.

## Category evidence

The historical lock and CLI use `GoldenCohortFindingCategoryAggregator` on
legacy agent results. Those results own the historical category comparison
(`Compliance`, `Cost`, `Critic`, `Topology` for `gc-001`). The December
Authority run had no legacy results. That means historical category evidence
is **unavailable**, not that it measured an empty set.

A separate Authority-native contract should use decision-grade findings from
the sealed findings snapshot, bound to its committed artifact inventory and
scoped to the same run. The observed `gc-001` snapshot had zero findings, six
checklist entries and six held-input groups. Checklist and held-input rows
explain what was or was not assessed. They are not substitute findings or
evidence of category absence. Before approving a separate versioned Authority
baseline, require a representative fixture that produces real sealed topology
and decision-grade findings, then repeat independent runs to establish
determinism. Keep the historical lock and its evidence source intact.
