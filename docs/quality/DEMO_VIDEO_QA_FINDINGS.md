> **Scope:** QA record of the 2026-12-10 gesture demo recordings and the catalog decision that followed. Not a buyer attestation, release gate, or claim that either clip is ready to send.

# Demo video QA findings

**Captured:** 2026-12-11 (America/New_York).  
**Recordings:** 2026-12-10 about 5:35 AM (America/New_York), on a Cursor cloud agent.  
**Catalog:** [`DEMO_VIDEO_COVERAGE.md`](./DEMO_VIDEO_COVERAGE.md).  
**Related:** [`UI_SCREEN_COVERAGE_SEQUENCE_2.md`](./UI_SCREEN_COVERAGE_SEQUENCE_2.md) (manual click coverage), [`MANUAL_QA_CHECKLIST.md`](./MANUAL_QA_CHECKLIST.md) § A.13 (screenshot capture), [`docs/go-to-market/DEMO_QUICKSTART.md`](../go-to-market/DEMO_QUICKSTART.md) (buyer scripts), [`docs/architecture/ui_routes.md`](../architecture/ui_routes.md) (how to open a screen).

## What was recorded

Two gesture clips, about one minute each. They were a first look, not a finished buyer cut. The files stayed in the agent artifact store and are not in git.

| Clip | Length | What the camera actually showed |
|------|--------|----------------------------------|
| ArchLucid | 60s | Home, architecture-package list, Contoso hardened review `6e8c4a10-2b1f-4c9a-9d3e-10b2a4f0c502`, finding "Demo finding — cost posture", then back to the package summary |
| SecureNow | 67s | Marketing sample `/securenow-sample`: synthetic possible-access paths, advisory cut points, and a short stop on `/why-securenow` |

Host for both: API `ArchLucid__StorageProvider=InMemory`, `Demo__SeedOnStartup=true`, UI `http://localhost:3000`.

## What the clips showed about the product

ArchLucid can walk a finished package on the demo seed. The seeded hardened review exposes a finding and a package summary. The same frames also show why this cut is not buyer-ready:

- A persistent simulator / practice banner.
- Finding detail with "not stored" for severity, category, and remediation.
- Two findings, so the package looks thin.

SecureNow's live operator queue was empty on that host. `GET /v1/operational-security/findings` and `GET /v1/operational-security/paths/ranked` both returned no rows. InMemory uses `NoOpOperationalSecurityFindingRepository`, so ingest does not leave a durable finding to record. The sample page is an honest fixture narrative. It is not Priorities & waves or Path inspect. The page also shows the beta NO_GO notice and repeats that the fixture is not a customer result. Those lines are correct and they dominate a one-minute recording.

## Direction

Screens and videos are different rows.

- A **screen** is one ID in `docs/architecture/ui_route_traffic_estimates.template.md` (reviews hub `RE`, review `RRE`, finding `RRF`, and the tab and help rows that workbook already tracks).
- A **chapter** is a 60–90 second clip that walks a few of those screens for one buyer job.
- "Every corner" means every buyer-relevant screen is assigned to some chapter. It does not mean one video per page. The workbook has on the order of 300 rows.

The impact question ("would this code change stale a demo?") is answered from the coverage table, not from a second route list:

- **Shell** is the shared chrome. A sidebar or operator-layout change touches every row with that shell.
- **Parent** is the route without a query. Review tabs (`?reviewTab=`) share the review page with `RRE`.
- **Chapter** is what to reshoot when a buyer-spine row is in that blast radius.

This map does not follow React imports. A child component is in scope when a person knows which page renders it. Auth callbacks, `/internal` pages, and the buyer-ranking exclusions in `INTERNAL_UX_RANKING_EXCLUDED_PATHS` are **out of demo**. They stay in the table so a new page cannot disappear, and they are not recording work.

Unassigned **later-chapter** rows are the corner backlog. They are not tech-backlog IDs. New workbook rows fail `scripts/ci/tests/test_demo_video_coverage.py` until the table is regenerated, which classifies them as later-chapter or out-of-demo.

## Active chapters

| Chapter | Job | Status after the gesture clips |
|---------|-----|--------------------------------|
| [AL-01](./DEMO_VIDEO_COVERAGE.md#al-01-finished-architecture-package) | ArchLucid finished package | Gesture recorded. Spine not accepted until a finding shows stored severity, category, and evidence. |
| [SN-01](./DEMO_VIDEO_COVERAGE.md#sn-01-possible-access-path) | SecureNow possible access path | Gesture recorded on `/securenow-sample` only. Operator chapter blocked until a ranked path exists. |

## Security, cost, reliability

- **Security.** Record synthetic fixtures only. Do not put a customer tenant, live subscription, or production finding on camera. SecureNow copy stays at "possible access path" and "advisory cut point".
- **Cost.** Two chapters are the recording queue. The rest of the table is inventory. Shooting every row would stale faster than it could be reviewed.
- **Reliability.** A clip is current only for the commit it was shot against, and only while its shell, parent pages, and fixture still match. The table is how QA notices that. It does not prove the clip is still true.
- **Scale.** Adding a chapter is a path set in `scripts/ci/demo_video_coverage.py`, then `--write`. The workbook remains the list of screens.

## Unresolved

- No SQL-backed or mock-harness SecureNow ranked path was available on the InMemory host, so SN-01's operator half is unrecorded.
- Gesture video files are not committed. The next recording should be stored with the commit SHA in the chapter status notes.
- Import-level blast radius is intentionally not built.
