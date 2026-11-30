> **Scope:** Contributor-reference — offline correlation of control-plane and managed-identity telemetry.

# SecureNow control-plane and managed identity telemetry (#8239)

[Issue #8239](https://github.com/joefrancisGA/ArchLucid/issues/8239) correlates pre-resolved evidence for:

- **Azure Portal** workloads — Activity Log (control plane)
- **Entra authentication methods** — managed-identity sign-in and audit streams
- **DevTest Labs**, **Site Recovery**, and **AI workloads** — Activity Log plus resource diagnostics (management vs data plane counts are reported separately)

Inputs are entitled, project-scoped telemetry rows and retention windows from an existing reader. Plane semantics mirror `EvidenceAuthority.EvidencePlane` in product code. This module does not ingest live logs or replace a SIEM.

## Rules

- **Unresolved targets:** missing `resource_id` yields `unresolved-target`; no channel claims are promoted.
- **Required channels:** each `WorkloadKind` declares required sources; missing diagnostics or Activity Log yields `partial`, not silent success.
- **Retention:** events older than `earliest_available_at` for a channel are `retention-gap`; unavailable retention metadata is `unavailable`.
- **Duplicates:** events dedupe on `(tenant, project, source, event_id)`.
- **Advisory safety:** `advisory_compromise_inferred` stays false in assessment; compromise correlation requires `independently_verified` plus observed telemetry anomalies — never advisory text alone.

## Focused checks

```sh
python -m unittest discover -s scripts/tests -p 'test_azure_control_plane_telemetry_evidence.py' -v
```