# FND-123 — agent engineering closeout (2026-12-07)

## Verified agent-owned scope

| Slice | Evidence |
| --- | --- |
| Independent worlds + bounded oracle | [`tests/assurance/fnd123/operational-worlds.json`](../../tests/assurance/fnd123/operational-worlds.json), [`evaluate_operational_impact.py`](../../scripts/assurance/evaluate_operational_impact.py) |
| Observation-window calibration controls | [`tests/assurance/fnd123/observation-windows.json`](../../tests/assurance/fnd123/observation-windows.json) |
| Adapter protocol + runtime candidate | [`run_operational_impact_adapter.py`](../../scripts/assurance/run_operational_impact_adapter.py), [`fnd123-runtime`](../../scripts/assurance/fnd123-runtime/) |
| Application assess/review APIs | `OperationalImpactEvaluator` (read-only slice) |
| PR assurance | [`.github/workflows/fnd123-operational-impact-assurance.yml`](../../.github/workflows/fnd123-operational-impact-assurance.yml) |
| Pinned offline replay record | [FND123_OPERATIONAL_IMPACT_ASSURANCE.md#verified-offline-closeout](FND123_OPERATIONAL_IMPACT_ASSURANCE.md#verified-offline-closeout) |

`promotionAuthorized` remains **false** in all offline reports. Synthetic CI success is not customer or release evidence.

## Not closed by this record (owner / release)

- Nominated RC strict signoff with `--require-operational-impact` on an **authorized** candidate SHA and independently reviewed pins ([RC runbook](../runbooks/RC_RELEASE_GATE.md#fnd-123-impact-evidence-for-a-nominated-rc)).
- Comparison against **authorized, comparable post-change observations** when custody supplies observation bundles and window pins.
- Live inventory graph discovery, portfolio optimization, and mounted product workflows (**FND-117–122** integration).

Owner tracking: **G-ASSURANCE-21** in [GTM_BACKLOG.md](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution).

## Commands (local)

```bash
python3 -m unittest discover -s scripts/ci/tests -p test_evaluate_operational_impact.py -v
python3 -m unittest discover -s scripts/ci/tests -p test_run_operational_impact_adapter.py -v
python3 -m unittest discover -s scripts/ci/tests -p test_paired_engine_evaluation.py -v
export PATH="$HOME/.dotnet:$PATH"
dotnet build scripts/assurance/fnd123-runtime/OperationalImpactRuntime.csproj -c Release
python3 scripts/ci/tests/verify_operational_impact_runtime.py \
  --dotnet "$(command -v dotnet)" \
  --assembly scripts/assurance/fnd123-runtime/bin/Release/net10.0/OperationalImpactRuntime.dll
```