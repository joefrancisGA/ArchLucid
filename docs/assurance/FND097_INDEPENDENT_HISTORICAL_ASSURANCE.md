> **Scope:** Engineering assurance for sealed reconstruction, recorded-input reproduction, and independent historical claim checks in the opt-in replay stack.

# FND-097 independent historical assurance

The three operations deliberately do not imply one another. Reconstruction checks the sealed descriptor and authorized retained artifacts. Recorded-input reproduction reuses the FND-095 worker and its stage and final comparison. Independent revalidation evaluates the original sealed claim against designated pinned observations without consuming the replay result or consulting the original graph, decision engine, or model. This slice does not perform current reassessment. A current configuration or policy is not a substitute for any historical pin.

| Product | Independently testable claim | Evidence and refusal boundary |
| --- | --- | --- |
| ArchLucid | A selected, structured `control-state-v1|resource|control|enabled-or-disabled` claim in the sealed final projection. | A separately retained, stage-bound `authority-control-observations-v1` source with complete coverage, exact subject, a pinned evidence reference, and an observation validity interval covering the original run time. Missing, expired, invalid, or conflicting observations are indeterminate. Arbitrary prose is not interpreted as a structured claim. |
| SecureNow | A sealed direct observed public-network-setting hop for the pinned inventory target. | Exact scoped inventory rows, observed public-network setting, successful complete capture, and the recorded target and freshness policy. Known setting keys are interpreted directly, without invoking graph construction. An absent or inferred hop does not establish the opposite. The result is about the observed setting, not end-to-end reachability. |

An authorized request selects the claim index and, optionally, supplies separately authorized replay execution. The service reuses FND-094 descriptor verification and FND-096 custody, restoration, and erasure checks. It checks actor/scope and custody receipts before releasing the separate append-only assurance record. It returns reconstruction readiness, reproduction status, and an independent supported, refuted, or indeterminate verdict. Drift identifies the first changed stage in deterministic dependency order, stages downstream of any changed stage, and whether the final projection changed. The audit records historical versions and scoped proof identifiers and does not copy original claim text or raw evidence. No production endpoint, capture process, customer write, or change to sealed history is introduced.

## Regression corpus and negative control

| Product | Independently observed evidence | Sealed reconstruction | Provider-disabled reproduction | Independent result |
| --- | --- | --- | --- | --- |
| ArchLucid | Retained control row agrees | Ready | Matches | Supported |
| ArchLucid | Retained control row explicitly contradicts | Ready | Matches | Refuted |
| ArchLucid | Independent observation not retained | Ready | Matches | Indeterminate |
| SecureNow | Canonical observed setting enabled | Ready | Matches | Supported |
| SecureNow | Recorded projection treated a historical metadata value as current, while the canonical captured setting was disabled | Ready | Matches | Refuted |
| SecureNow | Recorded projection found a hop, but there is no canonical observed setting | Ready | Matches | Indeterminate |

Expected answers are authored independently from the worker. The focused PR check requires all six positive-control/negative-control evidence files from the tested image, in addition to the existing tests and encrypted restore receipts. A gate that treats a replay match as truth cannot pass these fixtures. The suite also covers model retirement and changed runtime pins, partial reconstruction, restoration, stale and conflicting observations, tampered data, scope rejection, authorization changes, cancellation, audit failure and sealed-artifact immutability. Production observation availability, archived image approval, and findings outside these two narrow schemas are not established by fixture evidence.

## Persisted ArchLucid artifact control

The focused PR lane also writes an ArchLucid descriptor and its pinned synthetic artifacts to the actual local-file artifact store. It then opens a fresh store and passes the bytes through the governed reader and the same provider-disabled worker. A fixture-only table maps exact sealed run, role, schema, stage and attempt identities to local file paths. No production Authority bundle schema, custody policy, or store registration is changed.

| Persisted inputs | Reconstruction | Recorded replay | Independent verdict |
| --- | --- | --- | --- |
| Intact sealed claim and contradictory observation | Ready | Matches | Refuted |
| Missing historical typed input, exact copy under another project | Ready | Partial, no worker execution | Refuted |
| Same-length altered independent observation, exact copy in the permitted archive | Ready | Matches | Indeterminate |

The altered observation is not needed to reconstruct or reproduce the original output. Its invalid bytes are refused, and the intact archive cannot replace tampered primary content. The missing typed input is needed only for replay, and the reader does not look in another project to fill it. All three cases preserve the on-disk descriptor and artifacts during inspection. The PR check requires the three outcome records from the tested image. This is a persisted test of the local file and governed-read boundaries, not evidence of production archive or SQL custody.

## Persisted SecureNow artifact control

The matching SecureNow fixture writes a sealed direct-exposure descriptor,
historical inventory, policy, configuration and expected stage/final output to
the scoped local-file store. A fresh reader uses the independently pinned
descriptor commitment and the existing governed custody checks. The
provider-disabled replay worker reproduces the sealed historical projection,
while the independent oracle checks the canonical captured public-network
setting. The older metadata value and absent or inferred graph edges are not
independent observations.

| Persisted inputs | Reconstruction | Recorded replay | Independent verdict | Worker invocations |
| --- | --- | --- | --- | ---: |
| Intact sealed claim and contradictory observed setting | Ready | Matches | Refuted | 1 |
| Missing expected stage output, exact copy under another project | Ready | Partial | Refuted | 0 |
| Same-length tampered inventory, exact copy in the permitted archive | Partial | Partial | Indeterminate | 0 |

The expected stage output is needed by recorded replay, not reconstruction
or independent review. SecureNow's persisted inventory, unlike ArchLucid's
separate independent observation, is needed by all three. The tampered
inventory is never replaced from the archive, and neither blocked replay
emits a success receipt. The descriptor and all persisted files retain their
original byte fingerprints in each scenario. The focused Docker lane requires
each named test to pass exactly once and each corresponding receipt to carry
the expected outcomes, unchanged-file result and tested image ID. It retains
the six persisted receipts across both products. The fixture proves the
recorded public-network setting only, not end-to-end reachability, production
custody, or pilot readiness.

## Hosted verification and closeout

The delivered FND-097 scope is closed. The [focused hosted Docker job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46974715973/job/143798846833) tested `e221ba3cd557b2283db8409ca0ba2d977cb9eb72`, the head of [#8967](https://github.com/joefrancisGA/ArchLucid/pull/8967), merged as `9ac7d930f5263cb28c233579acad671267be8e5f`. The focused workflow, persisted fixture, and assurance guide matched the tested revision on master at closeout.

The [retained evidence archive](https://github.com/joefrancisGA/ArchLucid/actions/runs/46974715973/artifacts/15663288182) contains the TRX with 132 of 132 cases passed, no failures or skips, including all six named persisted cases. The six receipts match the tested image and report unchanged sealed-file fingerprints. Both intact cases reproduce the recorded projection while independently refuting the sealed claim. Missing inputs block worker execution without accepting a foreign-project substitute. Tampering yields an indeterminate claim verdict. SecureNow also blocks reproduction when its canonical inventory is tampered with, while ArchLucid can reproduce without its separate independent observation.

This closes assurance for the tested synthetic projections and governed read paths. It does not qualify production custody, representative customer replay, historical claims outside the fixture, or end-to-end reachability. Existing pilot gates are unchanged.
