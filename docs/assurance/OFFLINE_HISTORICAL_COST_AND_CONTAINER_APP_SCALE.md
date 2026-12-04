# Offline historical cost and Container App scale rehearsals

These diagnostics read supplied files only. They do not fetch prices, contact Azure, apply a plan, change a billing estimate on a live run, or prove invoice or deployed state.

## Historical cost (TB-2107)

Run `python3 scripts/assurance/reconcile_historical_engine_cost.py usage-and-rates.json`. The document has `from` (inclusive) and `until` (exclusive) UTC calendar days, a `usage` array, and a `rate_history` array. Each usage row has its exact `id`, `engine`, `utc_day`, and explicit integer `tokens` for `input`, `output`, and `reasoning`. Each rate row has `engine`, `from`, `until`, and `usd_per_million` for those same three classes as decimal strings.

Exactly one applicable rate per row is required for a full USD total. Missing or overlapping dates leave the affected row and the overall total unknown. The priced subtotal describes only the rows with evidence. The input should use stable engine identifiers and documented provider token categories. There is no fallback to current rates. This rehearsal does not establish usage completeness or adjust the runtime estimator.

## Saved Container App scale evidence (TB-1317)

Run `python3 scripts/assurance/compare_container_app_scale_evidence.py plan.json observed-app.json azurerm_container_app.api`. Use JSON from a saved Terraform plan and a previously captured Container App observation, with the exact app ID in both. Do not commit raw plan, configuration or observation exports. Terraform JSON can contain values unrelated to scale, which the report does not print.

The report distinguishes observed min and max values that match the proposed values, differ in a way the plan addresses, differ without explanation, or cannot be compared. A difference not explained by the plan calls for checking capture timing, plan refresh, and declared ownership. It does not establish a cause or authorization to change Azure.

The optional `provider_billing` section is a separately supplied ledger. Mark it `complete` only when all charges and credits for the same time window and USD currency are retained. Use `entries` with stable `id`, `utc_day`, `kind` (`charge` or `credit`) and positive-string `usd` amounts. Credits reduce only the supplied billed total, never the metered estimate. An incomplete ledger can report subtotals but not billed net.

For one existing named KEDA CPU Utilization rule, pass `--keda-rule app-cpu`. Missing, ambiguous or unknown observed settings remain unknown. A confirmed mismatch needs an explicit numeric target from both inputs. The output does not include other KEDA metadata.
