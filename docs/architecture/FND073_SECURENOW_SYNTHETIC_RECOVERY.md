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
