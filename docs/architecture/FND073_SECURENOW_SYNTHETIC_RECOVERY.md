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

## Production-path evidence

The durable monitor emits bounded measurements on the existing ArchLucid
OpenTelemetry meter. No provider, model, tenant, sample, trace, or evidence
identifiers are metric tags.

| Instrument | Meaning |
| --- | --- |
| `archlucid.provider_quality.admission.duration` | Elapsed durable admission, split into allowed, blocked, and probe outcomes |
| `archlucid.provider_quality.update.duration` | Elapsed completed durable observation update |
| `archlucid.provider_quality.observations` | New observations by supported, unsupported, contradicted, and unknown. Retries of the same sample do not add observations |
| `archlucid.provider_quality.transitions` | Committed quarantine, reopen, and recovery transitions returned by the store |
| `archlucid.provider_quality.recovery_probe.duration` | Time from an issued lease to the matching adjudication, by recovered or reopened outcome |

Use the approved production telemetry backend for the observation window. Record
window and release, sample counts, p95 admission and update latency against the
existing 250 ms budget, and p95 recovery-probe duration separately. Match possible
false quarantines to independently adjudicated healthy deployments in the
authorized, restricted evidence channel. A later successful probe alone does
not prove that a prior quarantine was wrong. Absent observations, no configured
durable state, and unavailable independent labels are insufficient evidence, not
zero false quarantines. No rollout or telemetry settings are changed by this
measurement.
