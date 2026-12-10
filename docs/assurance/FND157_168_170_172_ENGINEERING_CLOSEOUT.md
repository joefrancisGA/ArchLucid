# FND-157, FND-168, FND-170, FND-172 engineering closeout — test governance and evidence acquisition

**Status:** Engineering **closed** for the bounded slices below (2026-12-09). **FND-168**, **FND-170**, and **FND-172** rows were removed from the [active High table](../ACTIVE_TECHNICAL_BACKLOG.md). Full Critical/High backlog narratives for adaptive scheduling (FND-158–161) and mounted FND-148 product consumers remain on historical intent. Registered-oracle Test Aspects traceability (**FND-171**) closed 2026-12-10.

## Shipped surfaces

| FND | Deliverable |
| --- | --- |
| **157** | `EvidenceAcquisitionInvestigationCandidate`, `EvidenceAcquisitionMarginalValue`, and `EvidenceAcquisitionCandidatePlanner` (scope, staleness, prerequisite, redundant-probe filtering; ordinal vs calibrated marginal value without inventing utilities). TB-2414 `InformationGainInvestigationCandidate` mapping preserved. Per-id doc: [FND157 engineering closeout](FND157_ENGINEERING_CLOSEOUT.md). |
| **168** | `review_golden_cohort_baseline_change.py` review packet (existing) + closeout smoke and unit tests under `scripts/ci/test_review_golden_cohort_baseline_change.py` ([per-id closeout](FND168_ENGINEERING_CLOSEOUT.md)). |
| **170** | TRX-reconciled component verification receipt for FND-148 operational dependency checks (`record_fnd170_fnd148_verification_receipt.sh`, `fnd170-fnd148-review-receipt.json`). Per-id closeout: [FND-170 engineering closeout](FND170_ENGINEERING_CLOSEOUT.md). Mounted product consumer remains **out of scope** (see legacy incomplete row in scoped review evidence). |
| **172** | Strengthened topology merge metamorphic oracle (`TopologyAnalyzerMergeMetamorphicTests`) requiring `compute-without-network-anchor` on no-op merge; network-anchor control case documented in `INDEPENDENT_ORACLE_WORKED_CASES.md`. Per-id [FND-172 engineering closeout](FND172_ENGINEERING_CLOSEOUT.md) (2026-12-10). |

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~EvidenceAcquisitionCandidatePlannerTests'
dotnet test ArchLucid.Decisioning.Tests/ArchLucid.Decisioning.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~TopologyAnalyzerMergeMetamorphicTests'
python3 -m unittest discover -s scripts/ci -p test_review_golden_cohort_baseline_change.py -v
bash scripts/assurance/record_fnd170_fnd148_verification_receipt.sh
(cd scripts/assurance && python3 -m unittest test_fnd170_fnd148_verification_receipt_reconcile.py -v)
python3 -m unittest discover -s scripts/tests -p test_fnd157_168_170_172_governance_closeout_smoke.py -v
```

## Out of scope (unchanged long-form intent)

- FND-158–161 adaptive scheduling, budget admission, and FND-162 live product receipt producers beyond existing fixtures.
- Exhaustive Test Aspects LOC breadth outside the registered oracle manifest (FND-171 traceability slice closed 2026-12-10).
- FND-170 mounted-product consumer for operational dependency concentration (no HTTP-mounted consumer pinned yet).