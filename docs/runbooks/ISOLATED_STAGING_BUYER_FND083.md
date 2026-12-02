# Isolated staging buyer and FND-083 checks

Use the designated isolated non-production API and Worker on the same intended release, its matching UI, and a dedicated synthetic tenant, workspace and project. The shared staging deployment by itself does not identify that isolated scope. Neither procedure deploys a host or enables graph enforcement.

## Buyer evidence smoke

From `archlucid-ui`, set the two HTTPS origins and approved scope pins below. Use the existing staging secret channel to supply `LIVE_JWT_TOKEN` for an already provisioned Operator. Its tenant, workspace and project claims must match the specified synthetic scope in both the direct API and the browser proxy. Do not use a production token, admin provisioning endpoint, draft stub or local server.

- `PLAYWRIGHT_BASE_URL` and `LIVE_API_URL` must name the staged UI and API origins. Use the origins without trailing slashes.
- `ARCHLUCID_STAGING_SMOKE_TENANT_ID`, `ARCHLUCID_STAGING_SMOKE_WORKSPACE_ID` and `ARCHLUCID_STAGING_SMOKE_PROJECT_ID` pin the synthetic scope.
- Record the deployed UI and API revisions and verify the UI typecheck at the tested revision.

```sh
npm exec -- playwright test --config playwright.staging-buyer.config.ts
```

The existing simplified-pilot wizard helper verifies the edited name in the actual create request. The smoke then executes and finalizes that same synthetic review and verifies the browser opens the review. The API buyer summary and downloaded ZIP must identify the same review and manifest. The downloaded manifest bytes must match the size and SHA-256 in the export index. This is one bounded synthetic review, not an availability or broader release verdict. The configuration does not save screenshots, recordings or traces.

## FND-083 observation packets

Follow the [isolated deployment rehearsal](../library/FND083_ANALYTICAL_DEPENDENCY_GRAPH.md#isolated-deployment-observation-rehearsal). Read checkpoint evidence and publication events from the staged deployment for each exact execution. Capture before and after the actual redelivery, not just after the run. Build two normalized JSON packets from the restricted observations. The comparison is read-only and does not collect or authenticate the evidence itself.

Use the following shape for each packet. Use lowercase SHA-256 fingerprints, with stable input encoding on both sides. Use image digests without the `sha256:` prefix and fingerprints rather than raw scope, execution and checkpoint IDs.

| Field | Value |
| --- | --- |
| `format` | `fnd083-staging-v1` |
| `scope`, `api_image`, `worker_image`, `cohort` | Same isolated scope, image digests and synthetic cohort fingerprint in both packets |
| `observe`, `enforce` | Control is `false, false`. Shadow is `true, false`. Confirm effective host settings. |
| `cases` | An object with exactly `authority`, `securenow-full`, `securenow-carry-forward`, and `securenow-partial-identity` |

Each case has these fields:

| Field | Value |
| --- | --- |
| `execution`, `fixture` | Distinct execution fingerprint per run. Identical fixture fingerprint for the corresponding control and shadow cases. |
| `disposition`, `receipt` | `completed` and `legacy` for the three complete cases. `incomplete` and `none` for partial identity. |
| `publication` | Ordered logical output labels, without IDs. One authoritative publication or receipt for a completed case and an empty list for partial identity. |
| `redelivered_stage` | Logical name of the completed stage redelivered under the same admission. In partial identity use a completed prerequisite, not the withheld stage. |
| `before`, `after` | Objects keyed by logical stage. Each value contains `version` and `reference` fingerprints and actual positive integer `attempts` and `fence`. Include all observed persisted successful checkpoints. |
| `decisions` | Control is an empty list. For shadow, normalize actual decision events to `stage`, `mode` (`shadow`), `decision` (`reuse`, `recompute`, or `blocked`), and boolean `legacy_reuse` and `redelivery`. Mark redelivery only for the correlated event. Include the selected stage's reuse event. |
| `diagnostic_error` | Boolean derived from the observation window. A diagnostic sink error is not a pass. |

From the repository root:

```sh
python3 scripts/assurance/check_fnd083_staging_observation.py --off control.json --on shadow.json
```

A pass compares the supplied normalized observations. It neither attests the deployment independently nor authorizes enforcement. Keep the source logs, scope correlation and input packets in restricted rehearsal storage. Share the comparison verdict and reason code rather than raw evidence.
