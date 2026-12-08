# FND-193 engineering closeout — AI agent exposure regression gate

**Status:** Engineering complete (2026-12-08). Plan: [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md).

## Shipped

- Pinned synthetic snapshot and JSON oracle `tests/assurance/fnd193/ai-agent-exposure-regression-cases.json`.
- Harness: `AiAgentExposureFnd193RegressionGateTests` (+ FND-187–190 extensions in sibling closeouts).
- CI: `.github/workflows/fnd193-ai-agent-exposure-assurance.yml`.
- Python mirror: `scripts/tests/test_fnd193_ai_agent_exposure_oracle.py`.

## Not engineering (owner / GTM)

- Live dogfood on the ArchLucid Azure AI subscription.
- Matrix expansion **only when** product adds new exposure kinds (extend oracle cases in the same workflow).

## How reviewers run the gate

```bash
dotnet test ArchLucid.Application.Tests --filter FullyQualifiedName~AiAgentExposureFnd193RegressionGateTests
python3 scripts/tests/test_fnd193_ai_agent_exposure_oracle.py
```