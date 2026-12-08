# FND-131 — engineering closeout (2026-12-07)

**Status:** Engineering tracking **closed** for retained-path temporal assertion production, attack-path compatibility classifier adoption in Application, and intended-reachability persist-time classification. Authorized temporal manifests covering inherited controls, resource lifetime, and negative dependencies on live collectors remain **GTM only**.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Attack-path compatibility classifier | `TemporalAttackPathCompatibilityClassifier`, `PathTemporalSemantics` |
| Retained-path producer | `RetainedSecurityEvidencePathTemporalProducer`, `RetainedSecurityEvidencePathTemporalAssertionKeys` |
| Application adapter adoption | `TemporalPathEvidence` delegates to the classifier after hop/manifest binding validation |
| Retained-path review | `TemporalPathConclusionReview` (unchanged contract; uses adopted adapter) |
| Intended reachability wiring | `IntendedReachabilityEngine` debug classification on first path in batch |
| Regression | `TemporalAttackPathCompatibilityClassifierTests`, `RetainedSecurityEvidencePathTemporalProducerTests`, `TemporalPathEvidenceTests`, `TemporalPathConclusionReviewTests` |

## Behavioral honesty

- Snapshot-bound hop contributors do not claim proven effective validity or inherited-control completeness.
- Non-`IntendedReachability` path kinds return **unsupported-path-temporal-semantics** without inferring sequential ordering.
- No new finalize hook, HTTP route, or live evidence producer in this closeout.

## Explicitly not closed here (GTM)

| Follow-up | Tracking |
| --- | --- |
| Authenticated path temporal manifests and observations (inherited controls, negative dependencies, resource lifetime) on authorized live capture | **[G-ASSURANCE-43](../go-to-market/GTM_BACKLOG.md)** |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~TemporalAttackPathCompatibilityClassifierTests|FullyQualifiedName~RetainedSecurityEvidencePathTemporalProducerTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~TemporalPathEvidenceTests|FullyQualifiedName~TemporalPathConclusionReviewTests'
python3 scripts/tests/test_fnd131_closeout_doc_smoke.py
```