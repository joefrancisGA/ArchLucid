# FND-172 engineering closeout — topology merge metamorphic oracle

**Status:** Engineering **closed** for the bounded metamorphic slice (2026-12-10). Group closeout for **FND-157**, **FND-168**, **FND-170**, and **FND-172** remains [FND157_168_170_172 engineering closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md) (2026-12-09).

## Shipped

| Area | Evidence |
| --- | --- |
| Metamorphic tests | `ArchLucid.Decisioning.Tests/Topology/TopologyAnalyzerMergeMetamorphicTests.cs` — no-op merge invariance, idempotence, gate-rejected proposals, hub-spoke anti-pattern retention |
| Pinning gap on no-op merge | `No_op_merge_then_analyze_matches_original_structure_gaps` requires `compute-without-network-anchor` before and after empty merge so both sides cannot drop the finding together |
| Control case | `Network_anchor_control_does_not_emit_the_compute_only_gap` — no `compute-without-network-anchor`; requires `compute-not-contained-in-network` when a network anchor lacks valid containment |
| Worked cases | [Independent oracle worked cases](INDEPENDENT_ORACLE_WORKED_CASES.md) § Topology no-op and idempotence (FND-172) |
| Scoped review narrative | [FND-168 / FND-170 scoped review evidence](FND168_FND170_SCOPED_REVIEW_EVIDENCE.md) § FND-172 |
| Registry | `scripts/assurance/regression-evidence/independent-oracles.json` entries for registered metamorphic test methods |
| CI lanes | `.github/workflows/pr-independent-oracle-project-tests.yml`, `.github/workflows/fnd157-168-170-172-governance.yml` |

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj \
  --filter 'FullyQualifiedName~TopologyAnalyzerMergeMetamorphic'
```

Release configuration and full governance bundle (including FND-157, FND-168, FND-170) are in the [group closeout verification](FND157_168_170_172_ENGINEERING_CLOSEOUT.md#verification) section.

## Out of scope (long-form intent)

- Topology analyzer production behavior changes beyond what master already ships.
- New metamorphic fixtures or gap codes beyond the strengthened oracle and documented worked cases.
- Exhaustive whole-repository Test Aspects LOC breadth (registered-oracle traceability **FND-171** closed 2026-12-10).
- Sibling rows **FND-157**, **FND-168**, and **FND-170** (separate group slice; see group closeout).