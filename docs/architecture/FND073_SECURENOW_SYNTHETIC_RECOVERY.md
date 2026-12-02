# FND-073 SecureNow synthetic recovery

A SecureNow non-streaming completion that already has a provider-quality
recovery lease uses a synthetic inventory challenge in place of its path prompt.
It sends no customer inventory on that recovery call and does not add a provider
call. The provider must classify every row, including missing, redacted and
unrecognized values. Only an exact nonce and complete, correct response can
recover the current bound lease. Extra content is not verified. The existing
transport stamp, deployment/model version, trace binding and lease expiry still
apply. The path returns its deterministic stored summary for the recovery call.

The oracle checks this finite response only. It does not certify ordinary
provider output or authorize recovery for unrelated products or traces.
Synthetic results with no matching active lease do not count as observations.
No rollout thresholds, settings or defaults change.

The durable loopback-SQL replay supplies safe offline rollout evidence for six
default-policy scenarios: steady supported traffic with sparse contradictions,
coverage-limited and unknown-only evidence, mixed unsupported evidence, and
sustained contradicted or unsupported evidence. The gate requires zero healthy
false quarantines, detection of every degraded cohort, preservation of unknown
outcomes, and a 250 ms p95 budget for both update and admission operations.

This replay is policy-representative, contains no customer data and is not
production telemetry. Production-path telemetry and passing evidence on master
are still required before marking FND-073 complete.

## Production-path metrics and closeout

The existing `ArchLucid` meter now exposes these instruments from the process
and durable monitor implementations:

- `archlucid_provider_quality_operations_total` counts calls to the monitor, not
  provider requests, distinct evidence or unique adjudications.
- `archlucid_provider_quality_operation_duration_ms` measures admission or
  adjudication overhead. Durable timings include the state transaction and exclude
  the provider call.

Both instruments have three bounded dimensions: `backend` (`process` or
`durable`), `operation` (`admit` or `adjudicate`), and `outcome`. Admission
outcomes are `allowed`, `blocked`, `recovery_probe`, and `not_enforcing`.
Adjudication outcomes are `processed`, `quarantined`, `reopened`, and
`recovered`. `processed` includes unknown, duplicate, and unchanged cases.
Errors and caller cancellations have separate outcomes. Instrumentation does not
record identifiers, payloads, exception details, or raw independent evidence.
It runs after the durable transaction returns, outside any retryable callback.
The counters are not an alternate decision or audit record.

The durable monitor separately emits `archlucid.provider_quality.observations`
for accepted, deduplicated observations and
`archlucid.provider_quality.recovery_probe.duration` for the interval from
lease issuance to matching adjudication. These are not extra monitor calls.
Use the operation histogram for the 250 ms admission/update comparison. Do
not combine its samples with the compatibility duration series under
`archlucid.provider_quality.admission.duration` and
`archlucid.provider_quality.update.duration`.

On an authorized deployment at a pinned revision, preserve the observation window
and sample counts, report p50/p95 by backend and operation, and report blocked,
reopened, recovered, and error counts separately. Use the existing scoped audit
and independently adjudicated records to investigate false quarantines or
missed degradation. The metric counts alone cannot identify a false quarantine.
Keep rollout flags and thresholds unchanged when collecting evidence. An empty
window, disabled enforcement, or only offline fixtures cannot certify live
quarantine behavior. FND-073 should stay open until focused CI on master and a
representative deployment observation have both been recorded.

### Collect a reproducible observation

1. Record the authorized deployment and immutable application SHA, the included
   scrape targets, and explicit UTC start and end times. Split the observation
   if a rollout changes the executable revision, enabled backends, or enforcement
   posture. Keep the existing rollout flags and thresholds unchanged.
2. Evaluate the histogram over the full window, at its UTC end. For the classic
   Prometheus export, substitute the same window duration for `WINDOW` and the
   approved deployment selector for `SCOPE` in each expression. Verify actual
   instrument names, labels and units at the approved scrape surface first.

   ```promql
   histogram_quantile(0.95, sum by (backend, operation, le) (
     increase(archlucid_provider_quality_operation_duration_ms_bucket{SCOPE}[WINDOW])
   ))
   sum by (backend, operation) (
     increase(archlucid_provider_quality_operation_duration_ms_count{SCOPE}[WINDOW])
   )
   sum by (backend, operation, outcome) (
     increase(archlucid_provider_quality_operations_total{SCOPE}[WINDOW])
   )
   ```

   Repeat the quantile expression with `0.50` for the median. Report
   `admit` and `adjudicate` separately for each backend. Include count and p95
   together. Prometheus extrapolates counter increases to the window edges.
   Do not treat a zero/missing count, a scrape gap, or an unresolved
   bucket near the 250 ms budget as a pass. Keep errors, cancellations,
   quarantines, blocked admissions, reopening and recovery separate.
3. Reconcile the scoped audit with independent adjudications from the same
   deployment and window. Record the number of distinct quarantine decisions,
   how many were independently reviewed, confirmed false quarantines and unresolved
   reviews. If estimating the false-quarantine fraction for the reviewed cohort,
   use reviewed distinct decisions as the denominator and report coverage
   separately. Do not infer a zero rate from unreviewed decisions or extrapolate
   a selected review cohort to all traffic. Preserve restricted references outside
   the report and export only aggregate counts and the uncertainty.

### Summarize the approved aggregate export

Run the offline summarizer after collecting the above window. Export cumulative
buckets grouped by `backend`, `operation` and `le`, along with the separate
histogram count and outcome counts. The input is a normalized aggregate JSON
object, not raw series, traces, audit records or labels containing customer data.
Use an approved deployment alias and keep source queries and their approval
references with the restricted observation record.

| Input field | Shape |
| --- | --- |
| `schema_version`, `revision`, `deployment` | Version `1`, exact 40-character Git SHA and approved deployment alias |
| `start_utc`, `end_utc`, `scrapes_complete`, `quarantine_enforced` | Ordered UTC timestamps such as `2026-01-01T00:00:00Z` and two booleans from the observation |
| `backends` | Enabled metric backends, `process` and/or `durable` |
| `latency` | One row for each included backend and each of `admit` and `adjudicate` |
| Latency row | `backend`, `operation`, histogram `count`, ordered cumulative `buckets` pairs such as `[[100,80],[250,96],["+Inf",100]]`, and `outcomes` mapping the bounded instrument outcomes to counts |
| `quarantine_review` | Integer `distinct` decisions, `reviewed` distinct decisions assessed independently, `confirmed_false`, and `unresolved` among the reviewed decisions |

```sh
python3 scripts/assurance/summarize_fnd073_observation.py approved-aggregate.json
```

The report gives p50 and p95 estimates and their bucket bounds, separately for
each operation and backend. An estimate below 250 ms does not resolve a bucket
that straddles 250 ms. Empty or incomplete windows and count disagreements are
not latency passes. The false-quarantine range covers only the reviewed
decisions and treats unresolved reviews as uncertainty. With no reviewed
decisions, it reports no fraction. The tool does not fetch telemetry, validate
independence, attest representativeness or authorize a rollout.
