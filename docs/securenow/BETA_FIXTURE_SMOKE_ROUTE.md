# SecureNow beta — deterministic fixture smoke route (#5367)

Offline, **non-deploying** narrative for engineers validating the evidence spine. Each step maps to requirement rows in `BETA_EVIDENCE_MATRIX.json`.

| Step | Action (fixture / automated) | Requirements |
|------|------------------------------|--------------|
| 1 | Ingest normalized Azure inventory snapshot into tenant scope | FR-EV-01 |
| 2 | Materialize security graph; emit ranked `SecurityEvidencePath` with cited hops | FR-AP-01, FR-AP-03 |
| 3 | Open operational finding citing `PathId`; inspect hop provenance | FR-AP-02, FR-EV-03 |
| 4 | Open path inspect / architect metrics panels | FR-AP-05 |
| 5 | Create advisory remediation instance (no apply) | FR-RM-01 |
| 6 | Record **ChangeImplemented** attestation for out-of-band work | FR-RM-02 |
| 7 | Ingest **later** snapshot fixture; run verification evaluator | FR-RM-02, FR-RM-03 |
| 8 | Export audit association / evidence lineage where shipped | FR-EV-03, NFR-01 |

**Commands (candidates, not PASS witnesses):**

```bash
python3 scripts/ci/check_securenow_beta_evidence.py
dotnet test ArchLucid.Application.Tests --filter FullyQualifiedName~RemediationInstanceVerificationEvaluatorPathTests
dotnet test ArchLucid.Architecture.Tests --filter FullyQualifiedName~SecureNowProductBoundaryTests
```

Record workflow run IDs in the matrix `last_observed_run` field when promoting a row from **UNKNOWN**.
