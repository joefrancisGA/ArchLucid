# FND-202 SQL pairing — pilot ingress closure verification JSON

**Scope:** Disposable SQL catalog only (`SqlServerDisposablePersistenceFixture`). Not production SecureNow catalog proof.

## Tests

| Test | Layer | Proves |
| --- | --- | --- |
| `SqlPilotIngressClosureVerificationJsonTests` | Persistence | `RemediationInstances.VerificationResultJson` round-trips `pilotTicketClosureDecision`; `PilotIngressCloseAuthorization` reads persisted rows |
| `PilotIngressRemediationInstanceServiceCloseTests` | Application | `CloseAsync` fails when decision denies; advisory `TryCloseVerifiedAdvisoryInScopeAsync` is not invoked |
| `PilotIngressClosureRegressionOracleTests` | Application | JSON oracle varies one denial dimension per case (no SQL) |

## Operator execution

```bash
export ARCHLUCID_SQL_TEST='Server=127.0.0.1,1433;User Id=sa;Password=...;TrustServerCertificate=True;Initial Catalog=master'
bash scripts/ci/run_fnd200_pilot_ingress_sql_verify.sh
```

Skips when SQL is unavailable (local agents without Docker SQL).