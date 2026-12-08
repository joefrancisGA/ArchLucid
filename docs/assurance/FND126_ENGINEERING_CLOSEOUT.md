# FND-126 — agent engineering closeout (2026-12-07)

**Status:** Engineering tracking **closed** for receipt-backed posture ledger format 2, comparability contract, explicit baseline adoption API/UI, read-only preview, offline oracles, and disposable-SQL adoption proof. **Representative staging** adopt-twice verification remains **G-ASSURANCE-38** only.

## Verified agent-owned scope

| Slice | Evidence |
| --- | --- |
| Comparability decision table (offline + ledger pair) | [FND126 posture baseline comparability](FND126_POSTURE_BASELINE_COMPARABILITY.md); `PostureObservationComparability` + `scripts/ci/tests/test_fnd126_posture_baseline_contract.py` |
| Format **2** ledger (comparison axes, capture binding, scenario on exposures) | [#10094](https://github.com/joefrancisGA/ArchLucid/pull/10094) — `PostureProjectionComponents`, `PostureCaptureBinding`, `SecureNowPostureCapture` |
| SQL ledger append / conflict / adoption idempotency | `.github/workflows/fnd126-posture-ledger.yml`; [FND126 evidence record](FND126_POSTURE_BASELINE_COMPARABILITY.md#evidence-and-next-gate) |
| Explicit adoption + history | `POST /v1/infra-evidence/azure-inventory/baselines` + `SecureNow-Posture-Projection`; `SqlPostureObservationLedger.AdoptAsync` |
| Read-only preview | `GET …/posture-preview` + `SecureNowPosturePreview` |
| UI/BFF contract | `posture-adoption-forward.test.ts`, `SecureNowPosturePreview.test.tsx` (single confirm → single POST; no `DesignatedBy`) |
| Longitudinal consumers (regression only here) | `SecureNowPostureDeterioration`, `Fnd129SecureNowPostureReplayTests` |

## Not closed by this record (owner / GTM)

- **Live staging** walkthrough: adopt the **same** eligible observation twice via Infrastructure Overview; verify identical baseline id, one binding, prior designation still in history. → **[G-ASSURANCE-38](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**.
- **Common-version re-expression** across historical projections (explicit product/engineering batch).
- **Severity / asset criticality** on ledger rows when path/inventory contracts provide evidenced values (format 2 fields exist; capture leaves them null today).
- **FND-130+** temporal spine and downstream rows (longitudinal **FND-127**–**129** engineering closed per [FND127_128_129 engineering closeout](FND127_128_129_ENGINEERING_CLOSEOUT.md); owner longitudinal follow-up → **G-ASSURANCE-39**–**41**).

## Commands (local)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj \
  --filter 'FullyQualifiedName~PostureObservationLedgerFormatTests|FullyQualifiedName~PostureObservationComparabilityTests|FullyQualifiedName~SecureNowPostureDeteriorationTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowPostureCaptureTests|FullyQualifiedName~Fnd129SecureNowPostureReplayTests|FullyQualifiedName~PostureObservationComparabilityTests'
python3 scripts/ci/tests/test_fnd126_posture_baseline_contract.py
cd archlucid-ui && npm run test -- --run \
  src/lib/proxy/posture-adoption-forward.test.ts \
  src/lib/infra-evidence/securenow-posture-adoption-api.test.ts \
  src/components/infra-evidence/SecureNowPosturePreview.test.tsx
```

Reopen engineering only on a confirmed comparability or adoption-contract bypass, or on explicit owner authorization for a new projection or transport batch.