# FND-207 — Close out sponsor-report share authorization (read-only investigation)

**Backlog:** [`docs/ACTIVE_TECHNICAL_BACKLOG.md`](../../docs/ACTIVE_TECHNICAL_BACKLOG.md) — **FND-207** (Medium QA).  
**Tracking:** Chris (read-only investigation). **Budget:** one delivery path, ~1 hour agent time.  
**Not in scope:** confirmed bypass today, 1.0 release blocker, full master CI, customer-environment action, new authorization architecture, or product change unless the disposition is **concrete engineering gap** and the user authorizes a follow-up slice.

Load before work: [`docs/engineering/AGENTS.md`](../../docs/engineering/AGENTS.md), [`docs/library/ARCHITECTURE_INVARIANTS.md`](../../docs/library/ARCHITECTURE_INVARIANTS.md) (**INV-001** tenant isolation, authorization honesty). Treat closed **FND-061** / **FND-177** evidence-read census as settled; do not reopen unless this investigation finds a **new** sponsor-report-specific bypass.

---

## Goal

Determine whether **one externally relevant sponsor-report delivery path** always gates **newer or different content** on **current** server-side authorization (including architecture share revocation), and whether **cached decisions or alternate mechanisms** can outlive a grant.

Produce a **single disposition** with code references and, if engineering scope is closed, a backlog reconciliation entry.

---

## Pick exactly one pinned delivery path

Record the choice at the top of the closeout. Do not multi-path scope creep in this slice.

| ID | Path | When to pick |
| --- | --- | --- |
| **A (default)** | **Sponsor ROI HTTP API** — `GET v1/roi/sponsor-report`, `/board-pack`, `/export`, `/history` (`RoiController`) | Matches backlog wording “sponsor-report”; UI hub `/insights/sponsor-report` consumes these clients. |
| **B** | **Legacy reports summary** — `GET v1/reports/sponsor-report` (`SponsorReportController`) | Only if product confirms external shares still hit this contract. |
| **C** | **Reviewed portfolio HTML** — `GET v1/infra-evidence/remediation-factory/summary?view=reviewed-portfolio` (`SignedReviewedPortfolioReport`) | Sponsor-facing advisory HTML from signed spool; strong “pinned revision” story (`IssuedAt` / `ExpiresAt`, policy re-read, digest re-check). |
| **D** | **Preliminary architecture share record** — `POST v1/pilots/runs/{runId}/sponsor-preliminary-share` + the export/download the UI uses afterward | If the investigation target is **share recording + artifact download**, not live ROI rollup. |

If **A**, also note which sub-resource you traced (JSON summary vs board-pack vs export); one sub-resource is enough for closeout.

---

## Investigation protocol (read-only first)

### 1. Map the end-to-end delivery chain

From the HTTP route (or UI fetch wrapper) through to bytes returned:

1. **Authentication** — policy on controller (`ReadAuthority`, commercial tier, etc.).
2. **Scope** — `IScopeContextProvider` / tenant–workspace–project resolution.
3. **Share / visibility** — `ArchitectureShareAccessGate` / `IArchitectureShareAccessService` on **this** path (grep callers; absence is a finding to document, not assumed safe).
4. **Revision / artifact selection** — what pins “which run/manifest/summary” (sealed manifest hash, run list, signed spool digest, ETag input).
5. **Caching** — `ConditionalGetNegotiation` / ETag (`roi:sponsor-report*`), CDN/proxy headers (`Cache-Control` on reviewed-portfolio), in-process caches, warm paths tied to **FND-061** (only if this path uses them).

Cite files and methods (controller → application service → guard → repository).

**High-signal starting points for path A**

- `ArchLucid.Api/Controllers/Roi/RoiController.cs`
- `ArchLucid.Api/Controllers/Roi/RoiController.SealedManifestGuard.cs`
- `ArchLucid.Application/Roi/SponsorRoiBoardPackSealedManifestGuard.cs`
- `ArchLucid.Application/Roi/SponsorRoiSummaryBuilder.cs` (and export/history builders)
- `archlucid-ui/src/lib/fetch-sponsor-roi-summary-client.ts`, `fetch-sponsor-dashboard-bundle-client.ts`

**For path C**

- `ArchLucid.Api/Security/SignedReviewedPortfolioReport.cs`
- `ArchLucid.Api.Tests/Security/SignedReviewedPortfolioReportTests.cs` (variants: `policy-revision`, `wrong-scope`, expiry)

### 2. Answer the four backlog questions explicitly

| # | Question | Record |
| --- | --- | --- |
| 1 | Where is the **artifact revision** selected? | Run IDs, manifest hash, attestation digest, board-pack builder inputs. |
| 2 | What **authorization source** governs delivery? | JWT roles, architecture share row, sealed-manifest guard only, signed spool validity, etc. |
| 3 | Can **cached decisions** outlive revocation? | ETag 304 without re-checking share; signed proof still “valid” until expiry while share removed; stale policy snapshot. |
| 4 | Is **newer content** always gated on **current** grants? | After share DELETE / role change, does the same URL return 404/not-found (preferred) or stale 200? |

### 3. Negative-control reasoning (desk/tabletop; no live tenant required)

Using code + unit tests only, describe **expected** behavior when:

- Share revoked but caller still authenticated in tenant.
- Proof/spool attestation expires mid-request (`SignedReviewedPortfolioReport` re-read digest).
- Sealed manifest conflict (409) vs silent omission.

If behavior is **unverified in hosted config**, say so; route deploy unknowns to existing GTM/release ops rows — do not invent new GTM IDs unless owner asks.

### 4. Choose one disposition

| Disposition | Meaning | Next action |
| --- | --- | --- |
| **covered-by-current-controls** | Code + tests show current grants enforced at delivery; caches cannot serve cross-revocation content without re-authz. | Engineering closeout + remove FND-207 row from active backlog. |
| **concrete-engineering-gap** | Identified missing gate, wrong cache semantics, or revision not bound to authz. | Open a **separate** minimal fix PR (or new backlog row); FND-207 stays open until fix ships **or** gap is reclassified. |
| **deployed-behavior-unverified** | Code looks sound; hosted/CDN/share DB state not exercised. | Close **engineering** investigation only; note G-OPS / release follow-on; remove or narrow FND-207 per owner preference. |

---

## Deliverables

1. **`docs/assurance/FND207_ENGINEERING_CLOSEOUT.md`** (or `FND207_INVESTIGATION_RECORD.md` if disposition is deployed-behavior-unverified only) containing:
   - Pinned path ID (A–D) and sub-resource
   - Delivery chain diagram or bullet trace with file/method citations
   - Answers to the four questions
   - **Disposition** (one of three above)
   - **Non-claims** (no hosted proof unless you ran it)
   - Optional: link to new regression test PR if gap fixed

2. **If disposition is covered-by-current-controls (or investigation complete with no open engineering gap):**
   - Changelog bullet + remove **FND-207** table row and detail section from `docs/ACTIVE_TECHNICAL_BACKLOG.md`
   - Adjust Medium QA priority counts
   - Do **not** claim FND-061/FND-177 merge-gate restoration (**G-OPS-23** / **G-OPS-24**)

3. **If concrete gap:** file the smallest fix with a focused test; reference it from the closeout; leave FND-207 open until merged.

---

## Verification (pick what matches disposition)

**Read-only closeout (no code change):**

```bash
# Path A guards / builders (adjust filter if path B/C/D)
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~SponsorRoi|FullyQualifiedName~SealedManifest'

dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj \
  --filter 'FullyQualifiedName~SignedReviewedPortfolioReport|FullyQualifiedName~SponsorReport'
```

**If you add a regression:** scoped test only; no full solution build unless fixing production code.

---

## Agent constraints

- Default model: **Composer 2.5 slow** (`composer-2.5`).
- **No** `git commit` / PR unless the user names a branch or delegates branch naming (`cursor/<short-name>-1785`).
- Staged commits only for paths you change; do not `git add -A` on a dirty tree.
- Report verification actually run vs skipped.

---

## Done when

- Closeout doc exists at `docs/assurance/FND207_*.md` with a clear disposition.
- Active backlog reflects FND-207 state (removed if engineering closed, unchanged if gap remains).
- User can see **one paragraph executive summary**: path traced, disposition, and whether any sponsor-report share revocation risk remains.