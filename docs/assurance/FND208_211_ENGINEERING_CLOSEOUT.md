# FND-208–211 engineering closeout — 47-quality score movement prerequisites

**Status:** Engineering **closed** on trunk (2026-12-11).

**Disposition:** Delivers the cap ledger, scored substrate packet, empty owner-proof slots, and the cited retrieval profile for grounded review runs. Does **not** change published desk scores, authorize owner capture or finalize, or alter `PathRankingEngine` weights.

## FND-208 — Cap ledger

Machine-readable ledger beside the 2026-11-15 full desk:

- `docs/assessments/forty-seven-quality-cap-ledger.v1.json` (47 qualities, weight 120, both products).
- Cap classes: `honesty-copy-exhausted`, `substrate`, `owner-proof`, `commercial-b`.
- Drift guard: `scripts/ci/check_forty_seven_quality_score_unblock.py` (rejects ledger drift and cap-blocked score-lift changelog claims).

## FND-209 — Scored AI substrate packet

- `docs/assessments/scored-ai-substrate-packet.v1.json` pins SecureNow path explanation substrate, ArchLucid platform OpenAI / retrieval / PilotStrict references, and unchanged `PathRankingEngine` weights.
- `contentHash` is SHA-256 of the canonical body (excluding the hash field). The check script fails on hash mismatch.

## FND-210 — Owner-proof receipt slots

- `docs/assessments/owner-proof-receipt-slots.v1.json` keeps SecureNow non-fixture Reader capture and ArchLucid sealed tenant review slots **empty**.
- Fixture walks and the sample spine remain rejected fillers. Owner capture stays on the GTM backlog.

## FND-211 — Cited retrieval substrate

TB-595 **all-advanced-off** positive readiness (**1.0000** vs all-on **0.9792**) is recorded on the substrate packet. Grounded review agent retrieval uses that profile by default:

- `ArchLucid.Core/Configuration/GroundedReviewRetrievalOptions.cs` (`Retrieval:GroundedReview`, default `UseFaithfulnessCitedSubstrate=true`, profile key `all-advanced-off`).
- `RetrievalQuery.UseFaithfulnessCitedSubstrate` skips query rewrite / HyDE and Graph-RAG neighbor expansion (`RetrievalQueryService`, `IterativeRetrievalLoop`).
- `AgentPolicyPackRetrievalAppender` and `TopologyAgentHandler` set the flag for architecture-review agent prompts.

SecureNow path explanation remains stored-path plus Azure OpenAI or simulator; it does not inject vector retrieval hits.

## Verification

```bash
python3 scripts/ci/check_forty_seven_quality_score_unblock.py
python3 scripts/tests/test_forty_seven_quality_score_unblock.py
python3 scripts/tests/test_fnd208_211_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd208_210_score_unblock_backlog_smoke.py

export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Retrieval.Tests/ArchLucid.Retrieval.Tests.csproj --filter 'FullyQualifiedName~UseFaithfulnessCitedSubstrate'
dotnet test ArchLucid.AgentRuntime.Tests/ArchLucid.AgentRuntime.Tests.csproj --filter 'FullyQualifiedName~ComplianceAgentHandler'
```

## Out of scope

- Raising headline `(A)` on the 47-quality desk (next `/al-light` or full desk applies the ledger).
- Owner Reader capture, sealed tenant review finalize, SOC 2 CPA (**G-REAL-05**), third-party pen test (**G-ASSURANCE-02**), and GTM cohorts **M-90** / **M-44** / **M-91** / **M-92**.