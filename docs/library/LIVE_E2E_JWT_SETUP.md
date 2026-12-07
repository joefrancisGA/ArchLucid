> **Scope:** Contributor-reference — Live E2E — JwtBearer with a local RSA public key (CI / lab) - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Live E2E — JwtBearer with a local RSA public key (CI / lab)

> **Install order moved.** See [INSTALL_ORDER.md](../engineering/INSTALL_ORDER.md) for base toolchain; this doc covers JWT/E2E-only configuration **after** install.

## Objective

Run Playwright **`live-api-*.spec.ts`** against **`ArchLucidAuth:Mode=JwtBearer`** when Entra metadata is unavailable, by validating JWTs with **`ArchLucidAuth:JwtSigningPublicKeyPemPath`** plus **`JwtLocalIssuer`** / **`JwtLocalAudience`**.

## Run one disposable browser journey

From the repository root on a Docker-capable Linux or WSL checkout with the .NET SDK, UI dependencies, Playwright Chromium, OpenSSL, and Python with PyJWT and cryptography installed:

```bash
python3 scripts/ci/run_governance_approval_audit_e2e.py
python3 scripts/ci/run_governance_approval_audit_e2e.py --case worker
python3 scripts/ci/run_governance_approval_audit_e2e.py --case retry
python3 scripts/ci/run_governance_approval_audit_e2e.py --case retry-cancel
python3 scripts/ci/run_governance_approval_audit_e2e.py --case retry-publish-wins
python3 scripts/ci/run_governance_approval_audit_e2e.py --case retry-restart
python3 scripts/ci/run_governance_approval_audit_e2e.py --case graph-complete
python3 scripts/ci/run_governance_approval_audit_e2e.py --case graph-conflict
python3 scripts/ci/run_governance_approval_audit_e2e.py --case sealed-export
```

This local command owns a fresh loopback SQL Server container and starts the Release API in simulator mode. Each invocation selects exactly one case and rejects skipped results. The processes, SQL container and temporary credentials are removed on exit. No external API URL or existing catalog is used, and the command does not dispatch CI.

On a setup, execution, or proof failure, look for `archlucid-ui/test-results/e2e-runner-*/e2e-runner-failure.json`. It records the selected case, checkout revision when available, failing stage, last completed stage, elapsed time and budget, failure category, and process exit status when observed. Builds, SQL startup/readiness, fixture setup/readiness, API readiness, browser execution, and browser-proof validation are distinct stages with bounded waits. A process exit during setup is not a failed browser assertion. The report is written before cleanup and does not copy exception strings, command arguments, request data, or raw logs. It supplements the browser-specific report below.

- **Approval (default):** uses the seeded product-tour review and two scoped identities. Clicking Approve must retain the exact request and approve mode in the URL before form entry. The approval must survive reload and have exactly one matching durable audit event. On browser failure, the runner saves a compact JSON report under `archlucid-ui/test-results/approval-audit-*/`. It identifies the failing step, first same-origin browser failure (which may be a background request), and the related API request summary when its correlation ID is present in the local log. It contains no raw URLs, tokens, cookies, bodies or log lines.
- **Worker:** submits a review in the browser, pauses the original dedicated Worker after durable ingestion and before graph generation, and hard-stops it. The harness expires only the dead Worker's outbox lease in the disposable catalog. The replacement must acknowledge the same delivery, preserve the ingestion checkpoint and leave exactly one graph, which the browser must read back for that review. This is Authority pipeline recovery in simulator mode, not a proof of LLM resumption or deployment recovery.
- **Retry:** forces a graph-stage fault, then uses the review's actual Re-run control. The original review, ingestion checkpoint, and delivery must survive, with one graph, one seal, and one retry audit event.
- **Retry cancellation:** orders the two outcomes at a SQL publication boundary. If Cancel wins, the released Worker must leave the original review canceled with no seal. If publication wins, the browser must get a terminal conflict from Cancel and the same seal must remain readable.
- **Retry after restarts:** admits Re-run without a Worker, restarts the API without reseeding, and hard-stops the next Worker while it holds the delivery. A replacement must recover it after lease expiry, without reissuing Re-run or manually modifying the delivery row.

- **First-session graph:** runs the complete or conflicting ArchLucid scenario independently. The consistent case requires the submitted topology in the actual scoped graph response and in the browser after using the Load graph control. The conflicting case must not publish an architecture graph or a seal and must deny both finalization and Word export.
- **Sealed ZIP:** the owned harness can try the normal admitted Working draft workflow to create a review with asserted intake, then run approval and sealed ZIP verification with a distinct browser reviewer. It does not seed finding rows, fake engine coverage, or lower any gates. A seal is not proof of ZIP eligibility. The canned review serves as a negative control.

### Verify an export with a prepared evidence-backed review

The canned product-tour review is sealed but has no asserted intake. It can test approval, but its review ZIP is correctly blocked by the product's evidence gate. Do not change the gate for this test.

In a separate disposable SQL/API/UI stack, prepare a Working review with asserted intake that passes the normal review ZIP export eligibility checks. Seal it and leave it without prior approvals or ZIP exports. Configure `LIVE_E2E_APPROVAL_FIXTURE_RUN_ID`, the two scoped JWTs above (`LIVE_JWT_TOKEN` and `LIVE_JWT_PEER_TOKEN`), `LIVE_E2E_EXPORT_CONTROL_RUN_ID` for a second sealed review, and `LIVE_E2E_EXPORT_CONTROL_TOKEN` scoped to the control. The case requires a real browser download, comparison of ZIP contents with the approved seal, rejection of the other review, and one matching export audit event.

```bash
cd archlucid-ui
ARCHLUCID_PROXY_ALLOW_CLIENT_SCOPE_HEADERS=false ARCHLUCID_PROXY_TRUST_SERVER_SCOPE_ONLY=true \
LIVE_E2E_GOVERNANCE_SEALED_EXPORT=1 npx playwright test live-api-governance-approval-audit.spec.ts \
  --grep '@governance-sealed-export$' --workers=1 --retries=0
```

## Assumptions

- **Non-production only:** configuration validation rejects **`JwtSigningPublicKeyPemPath`** in Production (use Entra **`Authority`** + metadata there).
- **Claim shape:** tokens use short JWT claim names **`roles`** (array or repeated) and **`name`** aligned with **`LIVE_JWT_ACTOR_NAME`** (default **`JwtE2eAdmin`**). The API sets **`JwtBearerOptions.MapInboundClaims = false`** for this path so **`roles`** matches **`[Authorize]`** role checks.
- **Next.js BFF:** browser calls that go through **`archlucid-ui`’s API proxy** may not send **`Authorization`**; set **`ARCHLUCID_PROXY_BEARER_TOKEN`** to the same value as **`LIVE_JWT_TOKEN`** so the server attaches **`Authorization: Bearer`** upstream.
- **BFF Origin:** browser session-bootstrap requests must use the same host as the Next server URL (`localhost` vs `127.0.0.1`). The BFF validates `Origin` against `request.nextUrl.origin`; CI additionally passes its explicit `PLAYWRIGHT_BASE_URL` through `ARCHLUCID_BFF_ALLOWED_ORIGINS` for loopback-host parity. Production remains strict same-origin unless an operator explicitly configures an allowlist.
- **RSC / server `fetch`:** Run detail and other Server Components call the API **directly** (same origin as the proxy target, not via `/api/proxy`). **`getServerUpstreamAuthHeaders`** in **`archlucid-ui`** applies **`ARCHLUCID_PROXY_BEARER_TOKEN`** there too so JWT CI matches Playwright’s direct API auth.

## Constraints

- Issuer and audience on the API **must** match the mint script (`scripts/ci/mint_ci_jwt.py`).
- CI job **`ui-e2e-live-jwt`** is merge-blocking when enabled in **`.github/workflows/ci.yml`**; failures indicate JWT + UI proxy + RSC auth drift.
- **Private-beta gate:** **`ui-e2e-live-beta-access`** in **`ci.yml`** runs **`live-api-private-beta-access.spec.ts`** only, with **`NEXT_PUBLIC_ARCHLUCID_AUTH_MODE=jwt-bearer`** at build time and scope claims on the minted JWT — required before sending beta invites (TB-797). That `ci.yml` job is **`if: github.event_name != 'pull_request'`** and **`ci.yml` has no `push` trigger**, so it does **not** run on trunk merge. **`.github/workflows/private-beta-access-on-push.yml`** runs the same job name on **`push`** to **`main`/`master`** (and `workflow_dispatch`) without waiting for full regression, so the invite-wave path fires on trunk.
- **Simulator API startup:** `appsettings.Pilot.json` is a scale-honest overlay and must **not** ship `AgentExecution:Mode=Real` or a partial `AzureOpenAI` endpoint/deployment without an API key (that combination fails local `dotnet run`). Simulator live-API jobs still clear those keys via env (`AzureOpenAI__Endpoint=""`, `AzureOpenAI__ApiKey=""`, `AzureOpenAI__DeploymentName=""`, `AzureOpenAI__EmbeddingDeploymentName=""`) so a future overlay regression cannot fail `AzureOpenAiOptionsValidator`.
- **Scope binding (TB-925):** mint tokens with **`tenant_id` / `workspace_id` / `project_id`** claims (see **`scripts/ci/mint_ci_jwt.py --tenant-id …`**). The private-beta suite asserts **`GET /v1/scope`** and **`GET /v1/admin/users/invitations`** return **403** when **`x-tenant-id`** disagrees with the JWT claim. Under **DevelopmentBypass** with **`AllowTestActorHeaders=true`**, scope headers are honored at authentication time for E2E isolation only — that path must not ship to beta (**`AuthSafetyGuard`**).
- **Invitee principal (TB-927):** the **`invitee Operator accept → session → create review`** test walks **`POST /v1/auth/bootstrap/invitations/accept`** under an invitee JWT (not the admin-minted **`LIVE_JWT_TOKEN`**). CI seeds a platform user via harness **`POST /v1/e2e/platform-users`** (**`LIVE_E2E_HARNESS_SECRET`** must match **`ArchLucid:E2eHarness:SharedSecret`**). **`LocalTrialJwtIssuer`** pre-auth and session tokens require **`Auth:Trial:LocalIdentity:JwtPrivateKeyPemPath`** (same RSA private PEM as mint), **`JwtIssuer`**, and **`JwtAudience`** aligned with **`ArchLucidAuth:JwtLocalIssuer`** / **`JwtLocalAudience`**. Browser **`/api/proxy`** calls for invitee **`/api/auth/me`** must pass **`Authorization: Bearer`** from the invitee session token (proxy prefers the browser header over **`ARCHLUCID_PROXY_BEARER_TOKEN`**).
- **Expired invite recovery (wave 2):** harness **`POST /v1/e2e/invitations/set-expires`** forces **`ExpiresUtc`** in the past so **`GET /v1/auth/invitations/validate`** returns **`Expired`** without waiting for TTL.
- **Beta readiness diagnostics (TB-928):** before sending beta invites, admins can call **`GET /v1/admin/auth/configuration-diagnostics`** (not **`/v1/admin/auth-configuration`**, which 404s). The response includes **`operatorBaseUrlConfigured`**, **`localTrialIdentityConfigured`**, and **`misconfigurationHints`** for **`Email:OperatorBaseUrl`** and **`Auth:Trial:LocalIdentity`**. The same signals appear on **Settings → Identity providers** setup checklist.
- **Email-OTP invite path (not in jwt-bearer CI):** the private-beta push workflow builds with **`NEXT_PUBLIC_ARCHLUCID_AUTH_MODE=jwt-bearer`** only — it does **not** set **`NEXT_PUBLIC_ARCHLUCID_EMAIL_OTP_ENABLED`** or **`Auth:EmailOtp:Enabled`**. **`live-api-private-beta-wave-3.spec.ts`** gates the OTP placeholder on **`archlucid-ui/e2e/helpers/live-email-otp-harness.ts`**: enable both flags, supply a challenge-code capture sink, and set **`LIVE_E2E_EMAIL_OTP_CHALLENGE_CODE`** before running that lane locally or in a dedicated workflow.

## Architecture overview

**Nodes:** OpenSSL (RSA keypair), Python (**PyJWT** + **cryptography**), SQL catalog, **`ArchLucid.Api`**, Playwright, optional Next **`webServer`**.

**Edges:** Private key → mint script → **`LIVE_JWT_TOKEN`**; public PEM → API env; Playwright → direct API or Next proxy with **`ARCHLUCID_PROXY_BEARER_TOKEN`**.

## CI constants (subset job)

| Setting | Value |
|---------|--------|
| SQL database | **`ArchLucidLiveE2eJwt`** |
| **`ArchLucidAuth:JwtLocalIssuer`** | `https://ci.archlucid.local` |
| **`ArchLucidAuth:JwtLocalAudience`** | `api://archlucid-live-e2e-jwt` |
| Nightly (full suite) | DB **`ArchLucidLiveE2eNightlyJwt`**, issuer `https://nightly.archlucid.local`, audience `api://archlucid-live-e2e-nightly-jwt` |

## Local quick test

1. Generate keys and mint a token (see **`scripts/ci/mint_ci_jwt.py --help`**).
2. Point the API at the **public** PEM and set issuer/audience to match mint args.
3. Export **`LIVE_JWT_TOKEN`** and **`ARCHLUCID_PROXY_BEARER_TOKEN`** (same string) before **`npx playwright test`** (default live config).

## Related links

- [LIVE_E2E_AUTH_PARITY.md](LIVE_E2E_AUTH_PARITY.md)
- [LIVE_E2E_AUTH_ASSUMPTIONS.md](LIVE_E2E_AUTH_ASSUMPTIONS.md)
- [LIVE_E2E_HAPPY_PATH.md](LIVE_E2E_HAPPY_PATH.md)
