> **Scope:** Contributor-reference — offline exposure evidence for Cassandra, AI Foundry, and Machine Learning workloads.

# SecureNow service exposure evidence (#8238)

[Issue #8238](https://github.com/joefrancisGA/ArchLucid/issues/8238) extends the offline reference pattern with inventory-first exposure assessment across:

- **Microsoft.DocumentDB/cassandraClusters** — adjacent-network reachability, private endpoints, CassandraLogs/CassandraAudit telemetry completeness
- **AI Foundry** (`Microsoft.CognitiveServices/accounts` class workloads) — public vs private network posture, managed identities, connected data stores, DNS for private endpoints
- **Azure Machine Learning** — same network and dependency graph hooks with distinct `ServiceKind.MACHINE_LEARNING`

Inputs are already-resolved inventory rows, dependency graph edges, DNS checks, and telemetry flags from an entitled reader. The module composes with existing operational-dependency and inventory postures; it does not add a collector or Azure write path.

## Rules

- **No CVE inference:** advisory CVE lists may match a service kind for correlation only; `cve_exposure_inferred` stays false and reachability is never upgraded from CVE text.
- **Private endpoint + DNS:** when a private endpoint is configured, stale/missing DNS evidence is `missing-network-evidence`; explicit public resolution is `private-endpoint-dns-broken`.
- **Cassandra adjacent paths:** scoped subnet-to-cluster evidence is required before `adjacent-network-observed` is claimed.
- **Telemetry:** CassandraLogs and CassandraAudit must both be positively enabled for `complete`; either disabled channel marks telemetry `incomplete`.

## Focused checks

```sh
python -m unittest discover -s scripts/tests -p 'test_azure_service_exposure_evidence.py' -v
```