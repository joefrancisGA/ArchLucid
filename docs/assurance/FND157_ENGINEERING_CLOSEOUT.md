# FND-157 engineering closeout — evidence acquisition candidate planner

**Status:** Engineering **closed** for the bounded candidate-and-planner slice (2026-12-10). Complements the 2026-12-09 group summary in [FND157_168_170_172 engineering closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md) (FND-168, FND-170, FND-172 remain documented there).

## Shipped

| Area | Evidence |
| --- | --- |
| Candidate contract | `ArchLucid.Contracts/InfraEvidence/EvidenceAcquisitionInvestigationCandidate.cs` — scoped read-only probe candidate (hypothesis, question, scope, provenance, budget hints, staleness, prerequisites, assertion counts). |
| Marginal value contract | `ArchLucid.Contracts/InfraEvidence/EvidenceAcquisitionMarginalValue.cs`, `EvidenceAcquisitionValueKind.cs` — ordinal rank vs calibrated decision-loss reduction; factories do not invent calibrated utilities from rank alone. |
| Planner | `ArchLucid.Application/InfraEvidence/SecureNowArchitect/EvidenceAcquisitionCandidatePlanner.cs` — `SelectForScope` filters out-of-scope, stale (`StaleAfterUtc`), blocked prerequisites (`PrerequisiteProbeIds` vs `completedProbeIds`), and redundant identical hypothesis+question pairs; orders survivors by calibrated tier over ordinal (`EvidenceAcquisitionMarginalValueRanking`), then high-severity and assertion counts, then stable `CandidateId`. |
| TB-2414 mapping | `FromInformationGain` maps `InformationGainInvestigationCandidate` (TB-2414 information-gain order planner input) into FND-157 candidates without synthesizing calibrated marginal value from TB-2414 fields alone. |
| Unit tests | `ArchLucid.Application.Tests/InfraEvidence/EvidenceAcquisitionCandidatePlannerTests.cs` |

Downstream adaptive scheduling (FND-158), budget admission (FND-159), and review bridges consume these types but are **not** part of this closeout.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~EvidenceAcquisitionCandidatePlanner'
```

Optional group governance smoke (includes FND-168/170/172 artifacts):

```bash
python3 -m unittest discover -s scripts/tests -p test_fnd157_168_170_172_governance_closeout_smoke.py -v
```

## TB-2414 mapping note

**TB-2414** (`InformationGainInvestigationOrderPlanner`, **Done** 2026-12-04 per `docs/library/TECH_BACKLOG.md`) ranks `InformationGainInvestigationCandidate` rows for diagnostic information-gain ordering. FND-157 adds a parallel **evidence-acquisition** candidate shape with explicit scope, provenance, cost/budget fields, and admission-oriented metadata for later scheduling slices. `EvidenceAcquisitionCandidatePlanner.FromInformationGain` copies hypothesis, question, and assertion counts from the TB-2414 candidate and attaches caller-supplied `EvidenceAcquisitionMarginalValue` and provenance; ordinal mapping uses `FromOrdinalRank` only when calibrated loss is not provided.

## Out of scope (long-form intent)

- FND-158–161 (`EvidenceAcquisitionInvestigationScheduler`, review budget admission, exposure honesty, stopping rules) and FND-162 live product receipt producers beyond existing fixtures.
- FND-168 golden-cohort review, FND-170 TRX receipts, FND-172 topology oracle — separate per-id or group closeouts.
- FND-151–156 attacker-state stack, FND-156 symbolic receipts, FND-197.
- New planner behavior, production probe execution, runtime wiring of investigations, or information-gain utilities beyond existing contracts.