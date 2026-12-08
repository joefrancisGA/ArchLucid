# FND-110 — live SQL supersession proof (ops)

UI auto-bind and export parity (**3c–3d**) are closed in engineering. This checklist is the optional **ops** witness that sealed architecture run detail pins match SQL-backed supersession rows and the read API.

**Not merge authorization.** Run against disposable staging or a pilot SQL catalog with migration **454** applied.

## 1. Contract regressions (agent / CI)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~AssessmentCorrectionStatusProjectionTests'
```

Confirm **FND-110 3c**: projection matches when `OriginalAssessmentId` equals the architecture `Run.RunId` Guid.

## 2. HTTP read API (in-memory / TestHost)

```bash
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~AssessmentCorrectionStatusProblemDetailsHttpTests|FullyQualifiedName~Fnd110AssessmentCorrectionPinHttpIntegrationTests'
```

`Fnd110AssessmentCorrectionPinHttpIntegrationTests` seeds an in-memory supersession store and asserts `GET /v1/operator/assessment-corrections/{runId}` returns **AuthoritativeCorrected** when the descriptor pin matches. Pair with `SqlAssessmentCorrectionSupersessionStoreTests` on disposable SQL for persistence evidence.

## 2b. Ops curl template (no secrets in repo)

```bash
python3 scripts/assurance/print_fnd110_live_supersession_proof_template.py \
  --run-id '<architecture-run-guid>' \
  --descriptor-sha256 '<64-hex>' \
  --api-base 'https://<disposable-staging-host>'
```

Prints placeholder `curl` and header names only — mint JWT and connection string locally.

## 3. Live staging pin proof (human ops)

After Gate 1 or a sealed pilot review run:

1. Record **`runId`** from `GET /v1/architecture/review/{runId}` (committed run).
2. Record **`manifestHash`** / descriptor SHA-256 from the golden manifest summary (64 lowercase hex, no `sha256:` prefix in the query param).
3. Call (operator JWT + scope headers):

   `GET /v1/operator/assessment-corrections/{runId}?originalDescriptorSha256={digest}&coverageComplete=true`

4. Attach response JSON + `runId` + digest to release evidence. State explicitly whether supersession rows exist or the panel correctly reports **originalSealed**.

## 4. UI deep link sanity (mock CI)

Tagged mock spec `@fnd110-activity-export` on `playwright.mock.config.ts` — Activity tab loads the correction panel from `assessmentCorrectionExport=1`.

## 5. Authority conflict coupling (G-OPS-18 / FND-116)

Before claiming pilot closure alongside incremental reuse, run the FND-116 JSON oracle per [FND086_INCREMENTAL_EQUIVALENCE.md](FND086_INCREMENTAL_EQUIVALENCE.md) and [tests/assurance/fnd116/SQL_PAIRING.md](../../tests/assurance/fnd116/SQL_PAIRING.md). For the owner evidence block, use `python3 scripts/assurance/print_fnd086_gops18_pilot_evidence_template.py` (guarded in optional agent slices).