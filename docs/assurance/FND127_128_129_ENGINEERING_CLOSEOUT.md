# FND-127 / FND-128 / FND-129 — engineering closeout (2026-12-07)

**Status:** Engineering tracking **closed** for offline longitudinal deterioration, shadow longitudinal alerting, independent cumulative posture replay assurance, and operator **posture-preview** longitudinal receipt ([#10213](https://github.com/joefrancisGA/ArchLucid/pull/10213)). **Live** trajectory validation, authorized alert delivery, and release-custody paired receipts remain **GTM only** (**G-ASSURANCE-39**–**41**).

## FND-127 — deterioration and trend (verified)

| Slice | Evidence |
| --- | --- |
| Evidence-bound exposure, baseline delta, rolling window, rate/persistence | `SecureNowPostureDeterioration`, `SecureNowPostureTrend` |
| Regression | `SecureNowPostureDeteriorationTests`, `SecureNowPostureTrendTests`, `PostureExposureAssetDeltaTests` |
| Operator preview receipt | `SecureNowPostureOverview`, `SecureNowPosturePreview` ([#10213](https://github.com/joefrancisGA/ArchLucid/pull/10213)) |
| Design note | [FND127 / FND128 longitudinal slice](FND127_FND128_POSTURE_LONGITUDINAL_SLICE.md) |

**GTM:** **[G-ASSURANCE-39](../go-to-market/GTM_BACKLOG.md)** — representative live longitudinal posture trajectory on an authorized deployment (format **2** history + real capture cadence).

## FND-128 — shadow longitudinal alerting (verified)

| Slice | Evidence |
| --- | --- |
| Threshold policy surface | `PostureLongitudinalMateriality` |
| Shadow handoff into preview | `SecureNowPostureAlertHandoff`, `PostureAlertPreview` (no live customer notices) |
| Regression | `PostureLongitudinalMaterialityTests`, `SecureNowPostureAlertHandoffTests` |
| CI | `.github/workflows/fnd128-posture-alert-handoff.yml` |

**GTM:** **[G-ASSURANCE-40](../go-to-market/GTM_BACKLOG.md)** — authorized production or staging longitudinal alert delivery, tenant threshold calibration, and audit retention.

## FND-129 — cumulative replay assurance (verified)

| Slice | Evidence |
| --- | --- |
| Independent worlds + oracle | [FND129 cumulative posture replay](FND129_CUMULATIVE_POSTURE_REPLAY.md), `tests/assurance/fnd129/posture-worlds.json` |
| Product replay harness | `Fnd129SecureNowPostureReplayTests` |
| SQL receipt-to-ledger replay | `Fnd129SecureNowPostureSqlReplayTests`, `.github/workflows/fnd126-posture-ledger.yml`, `.github/workflows/fnd129-cumulative-posture-replay.yml` |
| Python compare + count receipts | `scripts/assurance/evaluate_cumulative_posture_replay.py`, `scripts/tests/test_fnd129_count_receipts.py` |
| Hosted SQL pin | [FND126 evidence record](FND126_POSTURE_BASELINE_COMPARABILITY.md#evidence-and-next-gate) (`fnd129-replay.trx`) |

**GTM:** **[G-ASSURANCE-41](../go-to-market/GTM_BACKLOG.md)** — archive paired ArchLucid/SecureNow cumulative replay receipts under release custody for an authorized candidate build (advisory gate input; not automatic promotion).

## Product preview extension (FND-127 receipt)

Posture preview (`SecureNowPostureOverview` / operator UI) exposes rolling-window delta, change-per-day, observed above-baseline days, sustained-above-baseline (bounded 7-day minimum span), asset churn (newly resolved), and **evidenced** critical-new counts via `PostureExposureAssetDelta`. Criticality is never inferred without a versioned method binding. This does not reopen the engineering row; live trajectory evidence remains **G-ASSURANCE-39**.

## Explicitly not closed in engineering

- Customer-visible longitudinal alerting, notification delivery, or obligation enforcement (**G-ASSURANCE-40**).
- Universal live-estate trajectory claims or performance benchmarks from self-reported replay counters (**G-ASSURANCE-39**, **G-ASSURANCE-41**).
- **Evidenced asset criticality on capture** — `SecureNowPostureCapture` keeps `CriticalityMethodId: unavailable` until an owner-approved versioned tier/criticality producer exists on snapshot paths (do not infer from severity or naming). Reopen only via explicit owner authorization for that producer batch.
- Reopen engineering only on a confirmed deterioration/replay contract bypass or explicit owner authorization for another producer/UI batch.

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SecureNowPostureDeteriorationTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SecureNowPostureTrendTests|FullyQualifiedName~PostureLongitudinalMaterialityTests|FullyQualifiedName~SecureNowPostureAlertHandoffTests|FullyQualifiedName~Fnd129SecureNowPostureReplayTests'
python3 scripts/tests/test_fnd129_count_receipts.py
python3 scripts/tests/test_fnd127_128_129_closeout_doc_smoke.py
```