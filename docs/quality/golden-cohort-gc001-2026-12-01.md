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

## Attribution across all 20 cases

The two `gc-001` captures are the templates for the entire recorded cohort.
Substituting only the case ID in `systemName`, without reserializing either
capture, reproduces **20 of 20** November locked hashes and **20 of 20**
December Authority hashes from the post-#8708 focused measurements. The
December hashes and evidence dispositions agreed in two disposable Simulator
runs. The original hosted December job failed before collecting these values.

The byte comparison identifies exactly three changed top-level fields for
every observed mismatch. The Authority fixture did not produce the three
Simulator-generated services or the SQL metadata datastore, and the same
four artifact names and media types carry a different producer. The rest of
the fingerprint input is byte-identical after accounting for the same case
ID. This is a change in the measured workflow's output, not a Hasher B
algorithm change and not evidence of twenty distinct product regressions.

Reproduce the attribution offline from the repository root:

```sh
python3 scripts/assurance/verify_december_golden_cohort_attribution.py
```

The [evidence bundle](../../tests/golden-cohort/evidence/december-2026-hasher-b.json)
contains the two original synthetic byte captures and the recorded December
observations. Base64 preserves the exact hashed bytes across checkouts. This
verifier reads the unchanged lock, rejects incomplete or inconsistent evidence,
and emits no re-lock data. It verifies the recorded replays, not a new product
run or a passing locked nightly.

## What the input actually supports

The [current request factory](../../ArchLucid.Core/GoldenCorpus/GoldenCohortArchitectureRequestFactory.cs) is byte-identical to the one at the [November source revision](https://github.com/joefrancisGA/ArchLucid/blob/eba31e39d41c7bc9ea06f89704a55982bcee71ff/ArchLucid.Core/GoldenCorpus/GoldenCohortArchitectureRequestFactory.cs). For `gc-001` it asks for a *target* architecture and supplies two design capabilities, `App Service or Container Apps` and `Azure SQL`. It attaches no resource inventory and initializes an empty intake transparency trail. Those capabilities express intent. They do not establish that a named service or database exists.

The captured November document names `rag-api`, `rag-openai`, `rag-search`, and `rag-metadata`. All four names are literals in the [legacy Simulator topology fixture](https://github.com/joefrancisGA/ArchLucid/blob/eba31e39d41c7bc9ea06f89704a55982bcee71ff/ArchLucid.Core/AgentSimulation/FakeScenarioFactory.Topology.cs), not supplied by the cohort input. The captured Authority document lists no services or datastores. This comparison does not show that Authority dropped supplied inventory. It also does not prove that Authority satisfies the target-design intent or can project those resource types when inventory is supplied.

Keep the legacy lock unchanged. The nightly `cohort-authority-contract` job runs that separate Authority check through the existing evidence tests: a typed App Service and Azure SQL capture accounted for by source identity, the same capture with the database removed and no inferred SQL row or finding, an optional-inventory hold, a required-inventory refusal, one cited finding on the sealed snapshot, and a design brief that seals target platforms with no observed azure-extractor pin. The job does not write this lock. A versioned Authority baseline or nightly cutover still needs an owner decision after two identical scheduled successes.

## Category evidence

The historical lock and CLI use `GoldenCohortFindingCategoryAggregator` on
legacy agent results (expected `Compliance`, `Cost`, `Critic`, `Topology`).
[Authority's sealed-run transition](https://github.com/joefrancisGA/ArchLucid/commit/6500b358ded0114c3c914c81ebfd7a28bb4fb7c9)
now marks a completed inline run `Committed`. The execute guard does not
run legacy agents again, and finalize reads the existing Authority seal.
That is why all 20 December rows lack the legacy category oracle. The
category evidence is **unavailable**, not a measured empty set or a passing
category comparison.

A separate Authority-native contract should use decision-grade findings from
the sealed findings snapshot, bound to its committed artifact inventory and
scoped to the same run. All 20 recorded Authority snapshots had zero findings,
six checklist entries and six held-input groups. Checklist and held-input rows
explain what was or was not assessed. They are not substitute findings or
evidence of category absence. [PR #8717](https://github.com/joefrancisGA/ArchLucid/pull/8717)
adds separate Authority controls for a cited finding, an optional-input hold,
and a required-input refusal. Those tests do not replace the locked legacy
gate. `cohort-authority-contract` schedules them and uploads `summary.json`.
A versioned Authority baseline or nightly cutover still needs an owner
decision after two identical scheduled successes. That summary is the
repeatable evidence. It is a separate file from `cohort.json`.
