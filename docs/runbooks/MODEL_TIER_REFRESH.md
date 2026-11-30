# Model tier refresh (TB-688)

Use this operator-triggered review when a new model is a plausible challenger, the incumbent is getting more expensive or slower, or a quarterly review turns up a reason to switch. The harness compares one **Economy**, **Standard**, or **Premium** tier at a time. Neither a new model release nor a passing report authorizes a deployment change.

## Freeze the comparison first

1. Record the tier, current effective deployment/config source, proposed test deployment, and each provider-reported model ID. Use a non-production Azure OpenAI resource with both named deployments. Use the expected version reported by the provider, not just a mutable deployment alias. This compares distinct model IDs, not a deployment alias change for the same model.
2. List the prompt-backed agent roles actually routed to that tier, accounting for agent mappings and task overrides. Select and freeze at least three existing synthetic golden-cohort cases per evaluated role. If the plan uses fewer cases or omits roles, treat it as exploratory, not a tier-wide rollout result. The harness still compares the prompt-backed Cost handler rather than the deterministic default Cost path.
3. Use one fixed prompt per agent. Omit `systemPrompt` to use the current built-in template, or provide the exact prompt used by the incumbent. Choose critical checks independently, before inspecting either arm's answers. Each selected agent needs at least one anchored critical expectation before its results can support a recommendation. Freeze rates and the policy before spending quota.
4. Set a primary benefit and explicit limits. `minimumBenefit` is a fractional reduction for `Cost` or `Latency` (0.10 means 10%). For `Quality` it is an absolute gain on the 0–1 scoring scale (0.02 means two points on a 100-point scale). `maximumCostRatio` and `maximumLatencyRatio` cap candidate / incumbent mean ratios for every measured agent. Allow a higher price only deliberately, for example when evaluating a Premium quality improvement.

This example shows the plan format. Its model labels and rates are illustrative and its cases have no independent critical labels, so it cannot justify a recommendation as written.

```json
{
  "schemaVersion": 1,
  "tier": "Economy",
  "incumbent": {
    "deployment": "incumbent-test",
    "modelId": "incumbent-model-version",
    "inputUsdPerMillion": 2,
    "outputUsdPerMillion": 4
  },
  "challenger": {
    "deployment": "challenger-test",
    "modelId": "challenger-model-version",
    "inputUsdPerMillion": 1,
    "outputUsdPerMillion": 2
  },
  "policy": {
    "primaryBenefit": "Cost",
    "minimumBenefit": 0.10,
    "maximumCostRatio": 1,
    "maximumLatencyRatio": 1.10
  },
  "agents": [
    {
      "agent": "Topology",
      "promptKey": "incumbent-fixed",
      "cases": [{ "id": "gc-001" }, { "id": "gc-002" }, { "id": "gc-003" }]
    }
  ]
}
```

Use the same per-case `criticalExpectations` structure as [TB-687](../library/AI_AGENT_PROMPT_REGRESSION.md#tb-687-paired-prompt-evaluation). Select only checked-in synthetic cases. Do not put credentials in the plan or send customer evidence.

## Run and read the report

Set the existing test credentials `ARCHLUCID_REAL_AOAI_TEST_ENDPOINT` and `ARCHLUCID_REAL_AOAI_TEST_KEY`. Both deployments come from the explicit test plan. The paid test runs only when the plan is set. PR and nightly workflows do not set it.

```bash
ARCHLUCID_MODEL_TIER_REFRESH_PLAN=/path/to/plan.json \
ARCHLUCID_MODEL_TIER_REFRESH_REPORT_DIRECTORY=artifacts/model-tier-refresh/2026-11-30 \
dotnet test ArchLucid.AgentRuntime.Tests -c Release --filter FullyQualifiedName~ModelTierRefreshLiveTests
```

The shared runner verifies actual deployment/model, requires both rendered messages to match, and alternates arm order by case. It uses the same structural and semantic floors, independent Critical checks, and bounds as TB-687. The result records individual calls and per-agent mean quality, estimated cost at frozen rates, and provider completion latency measured on the client (including retry time). Missing, invalid, or unpaired usage and latency **do not** become zero. The total cap is 24 logical completion calls, 4,096 output tokens per call, 384 KiB of input text in total, and six minutes for the run. The provider may retry its own transport.

Keep `model-tier-refresh-<plan-hash>.json` as the engineering artifact or link to it from the release PR. It includes the expected deployment/model and plan/cohort/floor hashes, test-mode label, observations and the appropriate configuration key. Hold on critical misses, model drift, score regressions or budget breaches. If the challenger clears the declared gates, the best result is `candidate-for-owner-review`, with `promotionAuthorized: false`. Repeat ambiguous or high-impact comparisons with a fresh cohort and check tail latency separately before claiming a broader improvement.

## Production decision and rollback

Check the existing TB-683 nightly trend and, where applicable, the [paired promotion preflight](../assurance/FND081_ENGINE_PROMOTION_GATE.md). TB-683 scores saved exemplars and does not substitute for this comparison. Record the actual observed benefit, the tested agents and coverage gaps, and the owner's explicit decision. A future config-only change should target the one selected `ArchLucid:AgentModelTiers:<Tier>DeploymentName` key, with the previous effective binding recorded for rollback. Revert that exact override or binding if the rollout misses its quality, cost, or latency criteria. The harness does not write config, author approvals, schedule provider work, or deploy.

Offline wiring and policy tests:

```bash
dotnet test ArchLucid.AgentRuntime.Tests -c Release --filter 'FullyQualifiedName~ModelTierRefreshTests|FullyQualifiedName~PromptAbRunnerTests'
```
