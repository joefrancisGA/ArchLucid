> **Scope:** Contributor-reference — Agent prompt regression guard - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Agent prompt regression guard

## Objective

Provide a **repeatable** local/CI hook that fails when simulator-mode agent outputs drift materially after prompt or handler changes — complementary to **Stryker** (mutation) and **line coverage**.

## Current state

| Layer | Role |
|--------|------|
| **`scripts/ci/prompt_regression_baseline.json`** | Committed **`minStructuralCompletenessByAgentType`** / **`minSemanticScoreByAgentType`** floors (**0.95** structural / **0.85** semantic for all four **`AgentType`** values today). **`assert_prompt_regression.py`** enforces Topology ≥ **0.9** / **0.5** minimums plus Cost / Compliance / Critic ≥ **0.85** / **0.7** minimums so the file cannot regress to placeholders. |
| **`scripts/ci/assert_prompt_regression.py`** | Validates baseline shape (four agent keys in each map) plus the Topology and Cost / Compliance / Critic floor thresholds above (merge-blocking in CI beside the dotnet contract test). |
| **`ArchLucid.AgentRuntime.Tests/Evaluation/PromptRegressionBaselineContractTests`** | Copies the baseline into **`Fixtures/Regression/`** at build and asserts each dedicated golden **`AgentResult`** JSON meets **`min*ByAgentType`** for its type: Topology **`golden-agent-result-valid.json`**, Cost **`golden-agent-result-cost.json`**, Compliance **`golden-agent-result-compliance.json`**, Critic **`golden-agent-result-critic.json`** under **`AgentOutputEvaluator`** + **`HeuristicAgentOutputSemanticEvaluator`**. |
| **`scripts/ci/assert_agent_reference_baselines.py`** | Validates paths in **`scripts/ci/agent-reference-baselines.json`** (golden fixture presence + parse guard); keep that list aligned when adding regressions fixtures. |

**Merge-blocking today:** Topology, Cost, Compliance, and **Critic** — each pair of structural + semantic scores is guarded by the baseline JSON, the Python script, and the contract test suite.

## Usage

From repo root:

```bash
python scripts/ci/assert_prompt_regression.py
dotnet test ArchLucid.AgentRuntime.Tests -c Release --filter "FullyQualifiedName~PromptRegressionBaselineContractTests"
```

CI runs the Python step and the full test suite (including the contract test).

## Evolution

- Raise **`min*ByAgentType`** only after golden fixtures still meet the new thresholds in **`PromptRegressionBaselineContractTests`**; when the Python script enforces different minimum bands for Topology versus Cost / Compliance / Critic, edit **`prompt_regression_baseline.json`**, **`assert_prompt_regression.py`**, and this doc together.
- Optional: emit **`artifacts/prompt_regression_metrics.json`** from tests and extend the Python script to diff across commits (heavier than evaluator-in-test).

## TB-687 paired prompt evaluation

The harness runs the real prompt-backed handlers for **Topology, Cost, Compliance, and Critic** against a bounded selection from the checked-in synthetic golden cohort. Cost here means the optional LLM handler, not the deterministic Cost path that ships by default. Both arms use the same provider instance, fixed settings, run/task IDs, and freshly built evidence for the same case. The second arm checks the exact rendered user-prompt hash **before calling the provider**. Alternate cases run B then A. Compare only results with the same observed model and deployment. The TB-683 nightly job still scores saved exemplars and does not launch A/B provider calls.

Prepare a local plan with one experiment per changed agent. Use candidate variants copied from your reviewed prompt source and pin the expected provider **response model ID**, not just the mutable deployment alias. This example is a format illustration, not benchmark evidence:

```json
{
  "schemaVersion": 1,
  "deployment": "test-deployment",
  "modelId": "provider-model-version",
  "experiments": [
    {
      "agent": "Topology",
      "baselineKey": "built-in",
      "candidateKey": "candidate-1",
      "candidatePrompt": "Replace this example with the complete candidate system prompt.",
      "cases": [{ "id": "gc-001" }, { "id": "gc-002" }, { "id": "gc-003" }]
    }
  ]
}
```

Omit `baselinePrompt` to use the current built-in prompt, or set it to the exact prior variant text. A case can include `criticalExpectations` entries with `id`, `category`, literal `messageContains`, and exact `evidenceRef`. Set those from independently reviewed synthetic case evidence before inspecting either answer. A critical match requires the expected message and anchor on a finding emitted at explicit Critical severity. An absent expectation is **not** evidence that the prompt never misses a critical finding. Keep real customer inputs, prompts containing credentials, and production endpoints out of the harness.

To run an opt-in evaluation, set the local paths below and configure the existing `ARCHLUCID_REAL_AOAI_TEST_ENDPOINT`, `ARCHLUCID_REAL_AOAI_TEST_KEY`, and `ARCHLUCID_REAL_AOAI_TEST_DEPLOYMENT` for a **test** deployment. Paid provider execution occurs only when you explicitly supply the plan:

```bash
ARCHLUCID_PROMPT_AB_PLAN=/path/to/local-plan.json \
ARCHLUCID_PROMPT_AB_REPORT_DIRECTORY=/path/to/local-report-directory \
dotnet test ArchLucid.AgentRuntime.Tests -c Release --filter FullyQualifiedName~PromptAbLiveTests
```

The report is `prompt-ab-<plan-hash-prefix>.json`. It records plan/cohort/floor hashes, prompt variant keys and hashes, observed model, per-case structural/semantic scores, critical misses, reported token usage, and aggregates by agent and arm. Optional `inputUsdPerMillion` and `outputUsdPerMillion` produce estimates at your pinned rates, excluding discounts or unreported provider charges. Missing usage is not treated as zero. Failed, unmatched, or model-drifted arms are incomparable. No prompt or response text and no credentials are written in the report.

At most 12 case/agent pairs (24 logical completion calls), 48 KiB of input text per call, 384 KiB of input text per plan, and 4,096 output tokens per call. The harness uses one handler attempt per arm, with per-arm and total deadlines. The provider SDK can still retry transport internally. This is a bounded test run, not production quota or invoice enforcement.

A candidate is only flagged **for owner review** with at least three comparable cases, an independently anchored critical check, all candidate quality floors met, no observed score or critical regression, and a measured quality or cost improvement. The heuristics and small corpus do not prove superiority. No job reads or writes production weights, registry state, or tenant data. Review borderline or high-impact changes on additional blinded cases before approving any separate production weight change.

Run the offline checks without provider credentials:

```bash
dotnet test ArchLucid.AgentRuntime.Tests -c Release --filter FullyQualifiedName~PromptAbRunnerTests
```

## Related

- [Model tier refresh (TB-688)](../runbooks/MODEL_TIER_REFRESH.md) reuses the paired runner but holds the rendered prompt fixed across two pinned model deployments.

- **`docs/MUTATION_TESTING_STRYKER.md`**
- **`ArchLucid.AgentRuntime.Tests/Evaluation/AgentOutputSemanticEvaluatorTests.cs`**
