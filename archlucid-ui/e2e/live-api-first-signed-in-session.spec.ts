/** First product session over the existing JWT/BFF, browser, API, and disposable SQL stack. */
import { randomUUID } from "node:crypto";
import { readFile } from "node:fs/promises";

import { expect, test, type APIResponse, type Page, type Request } from "@playwright/test";
import { strToU8, zipSync } from "fflate";

import { PARTIAL_INVENTORY_EVIDENCE_NOTICE } from "@/lib/analysis-coverage";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { BFF_SESSION_COOKIE_NAME } from "@/lib/proxy/bff-session-cookie";
import { BFF_CSRF_COOKIE_NAME, BFF_CSRF_HEADER } from "@/lib/proxy/bff-session-constants";

import {
  getRunDetailsWithTransientRetries, isArchitectureRunStatusCommitted, liveApiBase, toRunGuidPathSegment,
  waitForAuthorityBuyerSummaryGoldenManifest, waitForReadyForCommit,
} from "./helpers/live-api-client";
import {
  fetchAuthMeViaProxy, LIVE_E2E_DEFAULT_TENANT_ID, readClaimValue, writeJwtBrowserSession,
} from "./helpers/live-private-beta-access";
import {
  classifyFirstSessionGraphNotFound, firstSessionHttp, firstSessionPublicationReceipt, hasFirstSessionProblem,
} from "./helpers/first-session-http-evidence";
import { beginFirstSessionReviewOpenDiagnostics } from "./helpers/first-session-review-open-diagnostics";
import { ensureFirstSessionPurposeChooserClosed } from "./helpers/live-seat-scope-assertions";
import {
  ensureBuyerDeliverablesSectionExpanded, expectFinalizedManifestLinkVisible, expectLiveRunDetailPageReady,
  openReviewDetailWorkspaceTab,
} from "./helpers/operator-journey";
import {
  submitPrivateBetaSimplifiedPilotWizard, type PilotEvidenceZip,
} from "./helpers/private-beta-simplified-pilot-wizard";
import { readMainWordDocument, wordDocumentContainsReviewTitle } from "./helpers/word-export-review-title";

const enabled = process.env.LIVE_E2E_FIRST_SIGNED_IN_SESSION === "1";
const partialWarning = "partial-child-enumeration";
const evidenceConflictReason = "unresolved_evidence_conflict";
const appOrigin = process.env.PLAYWRIGHT_BASE_URL?.trim() || "http://127.0.0.1:3000";
const emptyInventoryCompanions = [
  "federated-credentials.json", "entra-group-memberships.json", "application-owners.json",
  "directory-role-assignments.json", "graph-app-role-assignments.json", "adf-linked-services.json",
  "adf-datasets.json", "adf-pipeline-flows.json",
];

type SessionProduct = "architecture" | "security";
type CaptureKind = "complete" | "incomplete-inventory" | "conflicting-evidence";
type Capture = {
  kind: CaptureKind; snapshotId: string; subscriptionId: string; resourceId: string; evidenceZip: PilotEvidenceZip;
};
type PathReport = {
  snapshotId?: string;
  analysisCoverage?: {
    resourceCoverage?: { evidenceArtifactId?: string; rows?: { resourceId?: string; reason?: string }[] };
    reasonCodes?: string[];
    canAssertAbsence?: boolean;
    stages?: { stage?: string; state?: string }[];
  };
};

function requireLoopback(value: string): void {
  const url = new URL(value);
  if (!["127.0.0.1", "localhost", "[::1]"].includes(url.hostname)
    || !["http:", "https:"].includes(url.protocol)
    || url.username || url.password) {
    throw new Error("First-session tests write test records and require the disposable loopback live harness.");
  }
}

async function signIn(page: Page, product: SessionProduct): Promise<void> {
  requireLoopback(liveApiBase);
  requireLoopback(appOrigin);
  const accessToken = process.env.LIVE_JWT_TOKEN?.trim();
  if (!accessToken) {
    throw new Error("First-session tests require a synthetic JWT from the local live harness.");
  }
  await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: product, url: appOrigin }]);
  await firstSessionHttp("sign-in-session", () => writeJwtBrowserSession(page, accessToken));
  const cookies = await page.context().cookies(appOrigin);
  // Assert the actual BFF session exists. /me alone can succeed with the CI proxy fallback.
  expect(cookies.some((cookie) => cookie.name === BFF_SESSION_COOKIE_NAME && cookie.httpOnly)).toBe(true);
  const me = await firstSessionHttp("sign-in-session", () => fetchAuthMeViaProxy(page));
  expect(readClaimValue(me.claims, "tenant_id")).toBe(LIVE_E2E_DEFAULT_TENANT_ID);
}

async function authenticatedMutationHeaders(page: Page, product: SessionProduct): Promise<Record<string, string>> {
  // Playwright's request client shares browser cookies but does not use the app's fetch wrapper.
  const csrf = (await page.context().cookies(appOrigin))
    .find((cookie) => cookie.name === BFF_CSRF_COOKIE_NAME && !cookie.httpOnly);
  if (!csrf?.value) {
    throw new Error("The signed-in test session has no CSRF token.");
  }
  return { Origin: appOrigin, "X-ArchLucid-Product-Line": product, [BFF_CSRF_HEADER]: csrf.value };
}

async function captureAzureEvidence(page: Page, kind: CaptureKind): Promise<Capture> {
  const subscriptionId = randomUUID();
  const scope = `/subscriptions/${subscriptionId}`;
  const group = `${scope}/resourceGroups/first-session`;
  const resourceId = `${group}/providers/Microsoft.Storage/storageAccounts/firstsessionstorage`;
  const account = {
    resourceType: "Microsoft.Storage/storageAccounts", resourceId, name: "firstsessionstorage",
    location: "eastus", resourceGroup: "first-session", properties: { allowBlobPublicAccess: true },
  };
  // Same real storage conflict used by the FND-116 SQL integration test. No mocked coverage or finalization.
  const resources = [
    account,
    {
      resourceType: "Microsoft.Network/virtualNetworks",
      resourceId: `${group}/providers/Microsoft.Network/virtualNetworks/firstsessionnetwork`,
      name: "firstsessionnetwork", location: "eastus", resourceGroup: "first-session",
      properties: { addressSpace: { addressPrefixes: ["10.43.0.0/16"] } },
    },
    ...(kind === "conflicting-evidence" ? [{ ...account, properties: { allowBlobPublicAccess: false } }] : []),
  ];
  const zip = zipSync({
    ...Object.fromEntries(emptyInventoryCompanions.map((name) => [name, strToU8("[]")])),
    "manifest.json": strToU8(JSON.stringify({
      schemaVersion: 1, scriptVersion: "first-session-test", collectionTimestamp: new Date().toISOString(),
      subscriptionId, subscriptionName: "First-session synthetic subscription", scope, switchesUsed: [],
      // A collection gap rejects analysis before FND-116 resource evidence can be produced.
      azModuleVersion: "test", warnings: kind === "incomplete-inventory" ? [partialWarning] : [],
    })),
    "resources.json": strToU8(JSON.stringify(resources)),
  });
  const evidenceZip = { name: "first-session.zip", mimeType: "application/zip", buffer: Buffer.from(zip) };
  const response = await firstSessionHttp("capture-upload", async () => page.request.post("/api/proxy/v1/azure-extractor/upload", {
    headers: await authenticatedMutationHeaders(page, "security"),
    multipart: { file: evidenceZip },
    maxRedirects: 0,
    timeout: 90_000,
  }));
  expect(response.status(), "capture-upload: unexpected HTTP status").toBe(202);
  const accepted = (await response.json()) as { snapshotId?: string };
  expect(accepted.snapshotId, "upload returns an exact snapshot ID").toMatch(/^[a-f0-9-]{36}$/i);
  return { kind, snapshotId: accepted.snapshotId!, subscriptionId, resourceId, evidenceZip };
}

function securityReportPath(snapshotId: string): string {
  return `/api/proxy/v1/operational-security/paths/report?snapshotId=${encodeURIComponent(snapshotId)}`;
}

async function timed<T>(phase: string, work: () => Promise<T>): Promise<T> {
  const started = performance.now();
  let status: "passed" | "failed" = "failed";
  try {
    const result = await test.step(phase, work);
    status = "passed";
    return result;
  } finally {
    // Failed timings locate blockers but do not establish a successful baseline.
    // Only timing and static scenario labels are logged, never session or capture identifiers.
    console.info("[first-session timing]", JSON.stringify({
      scenario: test.info().title, phase, status, elapsedMs: Math.round(performance.now() - started),
    }));
  }
}

async function expectPathReport(page: Page, capture: Capture): Promise<void> {
  let report: PathReport = {};
  const isFixtureAccount = (row: { resourceId?: string }) =>
    row.resourceId?.toLowerCase() === capture.resourceId.toLowerCase();
  await expect.poll(async () => {
    const response = await firstSessionHttp("security-report", () => page.request.get(securityReportPath(capture.snapshotId), {
      headers: { "X-ArchLucid-Product-Line": "security" }, timeout: 20_000,
    }));
    if (response.status() === 404) return "report-not-found";
    expect(response.ok(), `security-report: HTTP ${response.status()}`).toBe(true);
    report = await response.json() as PathReport;
    if (report.snapshotId !== capture.snapshotId) return "report-snapshot-mismatch";
    const coverage = report.analysisCoverage;
    const inventoryState = coverage?.stages?.find((stage) => stage.stage === "inventory_capture")?.state;
    if (capture.kind === "incomplete-inventory") {
      return inventoryState === "incomplete" ? "ready" : "inventory-not-incomplete";
    }

    if (capture.kind === "conflicting-evidence" && inventoryState !== "complete") {
      return "conflict-inventory-not-complete";
    }
    const resourceCoverage = coverage?.resourceCoverage;
    if (resourceCoverage?.evidenceArtifactId !== capture.snapshotId) return "resource-receipt-not-for-capture";
    if (capture.kind === "conflicting-evidence") {
      if (!coverage?.reasonCodes?.includes(evidenceConflictReason)) return "conflict-reason-missing";
      if (!resourceCoverage.rows?.some((row) => isFixtureAccount(row) && row.reason === evidenceConflictReason)) {
        return "fixture-account-conflict-missing";
      }
    }
    return "ready";
  }, { timeout: 90_000, message: `the report reflects the ${capture.kind} capture and its real coverage` }).toBe("ready");

  const coverage = report.analysisCoverage;
  if (capture.kind === "incomplete-inventory") {
    // An incomplete capture is not eligible for a complete analysis receipt.
    expect(coverage?.reasonCodes).toContain("inventory_coverage_unverified");
    expect(coverage?.canAssertAbsence).toBe(false);
  } else {
    expect(coverage?.reasonCodes).not.toContain("inventory_coverage_unverified");
    if (capture.kind === "conflicting-evidence") {
      expect(coverage?.canAssertAbsence).toBe(false);
    } else {
      expect(coverage?.resourceCoverage?.rows?.some(isFixtureAccount) ?? false,
        "the verified report covers the fixture's storage account").toBe(true);
    }
  }
}

async function finalizeArchReview(page: Page, runId: string): Promise<APIResponse> {
  return firstSessionHttp("review-finalize", async () => page.request.post(`/api/proxy/v1/architecture/review/${encodeURIComponent(runId)}/finalize`, {
    headers: await authenticatedMutationHeaders(page, "architecture"), timeout: 90_000,
  }));
}

async function readReviewPublication(page: Page, runId: string) {
  return firstSessionHttp("review-publication", async () => {
    const response = await page.request.get(`/api/proxy/v1/authority/reviews/${encodeURIComponent(runId)}/buyer-summary`, {
      headers: { "X-ArchLucid-Product-Line": "architecture" }, timeout: 5_000,
    });
    return {
      httpStatus: response.status(),
      ...(response.ok() ? firstSessionPublicationReceipt(await response.json()) : {}),
    };
  });
}

// The BFF handshake carries the ephemeral test JWT. Do not upload it in browser traces.
test.use({ viewport: { width: 1440, height: 1050 }, trace: "off" });

test.describe("first signed-in session on disposable SQL", { tag: ["@first-signed-in-session"] }, () => {
  test.skip(!enabled, "Only the disposable JWT harness with LIVE_E2E_FIRST_SIGNED_IN_SESSION=1 may run this suite.");
  test.describe.configure({ timeout: 360_000 });

  for (const partial of [false, true]) {
    const label = partial ? "partial evidence" : "complete evidence";
    test(`SecureNow: signed in → findings → diagram → Mermaid export (${label})`, async ({ page }) => {
      await timed("sign-in to authenticated session", () => signIn(page, "security"));
      const capture = await timed("submit evidence to capture accepted", () =>
        captureAzureEvidence(page, partial ? "incomplete-inventory" : "complete"));
      await timed("capture accepted to analysis evidence ready", () => expectPathReport(page, capture));
      const panel = page.getByTestId("attack-path-report-section");
      await timed("analysis evidence ready to findings visible", async () => {
        await page.goto(`/governance/remediation-factory?toSnapshot=${capture.snapshotId}#attack-path-report`, {
          waitUntil: "domcontentloaded",
        });
        await ensureFirstSessionPurposeChooserClosed(page);
        await expect(panel).toBeVisible({ timeout: 60_000 });
        await expect(panel.getByTestId("analysis-coverage")).toBeVisible({ timeout: 60_000 });
      });
      const coverageNotice = panel.getByTestId("analysis-coverage");
      if (partial) {
        await expect(coverageNotice).toContainText(/partial|incomplete|not assessed|not evaluated/i);
      }
      await expect(panel.getByTestId("attack-path-report-load-failure")).toHaveCount(0);

      const query = new URLSearchParams({
        snapshotId: capture.snapshotId, diagramSubscription: capture.subscriptionId, mermaidMode: "executive",
      });
      const diagram = page.locator('[data-testid="architecture-diagram-svg-host"] svg').first();
      const diagramCoverage = page.getByTestId("infra-diagrams-partial-evidence-notice");
      async function expectDiagramAndCoverage() {
        await expect(page.getByTestId("archlucid-wordmark-link")).toHaveText(/SecureNow/, { timeout: 60_000 });
        await expect(diagram).toBeVisible({ timeout: 90_000 });
        await expect.poll(() => new URL(page.url()).searchParams.get("snapshotId")).toBe(capture.snapshotId);
        if (partial) {
          await expect(diagramCoverage).toBeVisible();
          await expect(diagramCoverage).toHaveText(PARTIAL_INVENTORY_EVIDENCE_NOTICE);
        } else {
          await expect(diagramCoverage).toHaveCount(0);
        }
      }

      await timed("findings to rendered diagram", async () => {
        await page.goto(`/governance/infrastructure/diagrams?${query}`, { waitUntil: "domcontentloaded" });
        await expectDiagramAndCoverage();
      });
      async function downloadMermaid() {
        const downloadControl = page.getByTestId("infra-diagrams-export-mmd");
        await expect(downloadControl).toBeEnabled();
        const [download] = await Promise.all([page.waitForEvent("download"), downloadControl.click()]);
        expect(download.suggestedFilename()).toMatch(/\.mmd$/i);
        const data = await readFile(await download.path(), "utf8");
        expect(data).toMatch(/\b(?:flowchart|graph)\s+(?:TD|TB|LR|RL|BT)\b/);
        expect(data).toMatch(/firstsession(?:storage|network)/i);
        // Compare Mermaid source without comments such as export metadata.
        return data.split(/\r?\n/).map((line) => line.trim()).filter((line) => line && !line.startsWith("%%"));
      }

      const original = await timed("rendered diagram to Mermaid download verified", downloadMermaid);
      if (partial) {
        await timed("partial evidence remains usable after reload and export", async () => {
          await page.reload({ waitUntil: "domcontentloaded" });
          await expectDiagramAndCoverage();
          expect(await downloadMermaid()).toEqual(original);
          await expect(diagramCoverage).toBeVisible();
        });
      }
    });

    test(`ArchLucid: signed in → review → findings and diagram → export decision (${label})`, { tag: partial ? "@first-session-archlucid-conflict" : "@first-session-archlucid-complete" }, async ({ page, request }) => {
      await timed("sign-in to authenticated session", () => signIn(page, "security"));
      const capture = await timed("submit evidence to capture accepted", () =>
        captureAzureEvidence(page, partial ? "conflicting-evidence" : "complete"));
      await timed("capture accepted to analysis evidence ready", () => expectPathReport(page, capture));
      const topologyLabel = `First Session Network ${capture.snapshotId.slice(0, 8)}`;
      const wordExportReviewName = `WordProof-${randomUUID().replaceAll("-", "")}`;
      const runId = await timed("analysis evidence ready to review workspace opened", async () => {
        await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: appOrigin }]);
        // Pin the uploaded ZIP for findings and supply independently asserted diagram topology.
        const marker = capture.snapshotId.slice(0, 8);
        const diagram = {
          name: "first-session-architecture.mmd",
          contentType: "text/vnd.mermaid",
          content: `flowchart LR\n  network["${topologyLabel}"] --> storage["First Session Storage ${marker}"]`,
        };
        const id = await submitPrivateBetaSimplifiedPilotWizard(
          page, capture.evidenceZip, diagram, partial ? undefined : { reviewName: wordExportReviewName },
        );
        const reviewOpenDiagnostics = await beginFirstSessionReviewOpenDiagnostics(page, appOrigin, toRunGuidPathSegment(id));
        try {
          await page.goto(`/architecture/reviews/${encodeURIComponent(id)}`, { waitUntil: "domcontentloaded" });
          await expectLiveRunDetailPageReady(page, 90_000);
        } catch (error) {
          if (reviewOpenDiagnostics) {
            try {
              const body = JSON.stringify(await reviewOpenDiagnostics());
              console.info("first-session-review-open:", body);
              await test.info().attach("first-session-review-open", { body, contentType: "application/json" });
            } catch {
              // Diagnostic failures must not replace the original failure.
              console.info("first-session-review-open: unavailable");
            }
          }
          throw error;
        }
        await openReviewDetailWorkspaceTab(page, id, "findings");
        await expect(page.getByTestId("run-detail-findings-workspace")
          .or(page.getByTestId("review-workbench-column-findings")).first()).toBeVisible();
        return id;
      });
      if (partial) {
        await timed("unresolved capture is not published as a sealed review", async () => {
          await expect.poll(() => readReviewPublication(page, runId), {
            timeout: 90_000, message: "the conflicting run reaches a terminal hold without a seal",
          }).toMatchObject({ httpStatus: 200, status: "Failed", hasGoldenManifest: false });
          const graph = await firstSessionHttp("review-graph", () => page.request.get(
            `/api/proxy/v1/evidence-graph/reviews/${toRunGuidPathSegment(runId)}`, {
              headers: { "X-ArchLucid-Product-Line": "architecture" }, timeout: 20_000,
            },
          ));
          expect(graph.status(), "the inline conflicting run must not publish an architecture graph").toBe(404);
          expect(classifyFirstSessionGraphNotFound(await graph.text())).toBe("graph-snapshot-unavailable");
          await page.reload({ waitUntil: "domcontentloaded" });
          await expectLiveRunDetailPageReady(page, 90_000);
          await expect(page.getByTestId("review-package-failure-recovery")).toBeVisible();
          console.info("first-session-proof: conflict-unpublished=passed");
        });
      } else {
        await timed("review snapshots published", async () => {
          await openReviewDetailWorkspaceTab(page, runId, "architecture");
          await expect(page.getByTestId("review-detail-workspace-panel-architecture")
            .or(page.getByTestId("review-workbench-column-architecture")).first()).toBeVisible();
          try {
            await expect.poll(async () => firstSessionHttp("review-graph", async () => {
              const response = await page.request.get(`/api/proxy/v1/evidence-graph/reviews/${toRunGuidPathSegment(runId)}`, {
                headers: { "X-ArchLucid-Product-Line": "architecture" }, timeout: 20_000,
              });
              if (response.status() === 404) {
                return classifyFirstSessionGraphNotFound(await response.text());
              }
              if (!response.ok()) {
                return `graph-http-${response.status()}`;
              }
              const graph = await response.json() as { nodes?: { label?: string }[] };
              if (!graph.nodes?.length) return "graph-empty";
              return graph.nodes.some((node) => node.label === topologyLabel) ? "graph-has-submitted-topology" : "graph-topology-mismatch";
            }), { timeout: 90_000, message: "the review has a published architecture graph" }).toBe("graph-has-submitted-topology");
          } catch (error) {
            const receipt = await readReviewPublication(page, runId).catch(() => ({ status: "unavailable" }));
            await test.info().attach("review-publication", { body: JSON.stringify(receipt), contentType: "application/json" });
            throw error;
          }
          // A mounted findings panel can be empty while the run is still processing or has rolled back.
          await expect.poll(() => readReviewPublication(page, runId), {
            timeout: 30_000, message: "the review has published a findings snapshot, even if it contains no findings",
          }).toMatchObject({ httpStatus: 200, hasFindingsSnapshot: true });
          console.info("first-session-proof: graph-api=passed");
        });

        await timed("review finalized and manifest published", async () => {
          await firstSessionHttp("review-readiness", () => waitForReadyForCommit(request, runId, 90_000));
          // The wizard may have already sealed the review. The first session must not repeat that mutation.
          const { run } = await firstSessionHttp("review-readiness", () => getRunDetailsWithTransientRetries(request, runId));
          if (!isArchitectureRunStatusCommitted(run?.status)) {
            const finalized = await finalizeArchReview(page, runId);
            expect(finalized.ok(), `review-finalize: HTTP ${finalized.status()}`).toBe(true);
          }
          // The run status alone is not the published seal that the review page reads.
          await firstSessionHttp("review-readiness", () => waitForAuthorityBuyerSummaryGoldenManifest(request, runId, 90_000));
        });

        await timed("published graph renders the submitted topology", async () => {
          const graphRunId = toRunGuidPathSegment(runId);
          const query = new URLSearchParams({ runId: graphRunId, graphMode: "architecture", presentation: "graph" });
          await page.goto(`/insights/evidence-graph?${query}`, { waitUntil: "domcontentloaded" });
          await page.getByRole("group", { name: "Graph scope" })
            .getByRole("link", { name: "Architecture graph", exact: true }).click();

          await page.waitForURL((url) =>
            /^\/architecture\/architectures\/[^/]+\/graph$/.test(url.pathname)
            && url.searchParams.get("runId") === graphRunId
            && url.searchParams.get("graphMode") === "architecture"
            && url.searchParams.get("presentation") === "graph");

          await expect(page).toHaveURL(/^\/architecture\/architectures\/[^/]+\/graph(?:\?.*)?$/);

          const currentUrl = new URL(page.url());
          expect(
            /^\/architecture\/architectures\/[^/]+\/graph$/.test(currentUrl.pathname),
            `unexpected graph pathname: ${currentUrl.pathname}`,
          ).toBe(true);
          expect(currentUrl.searchParams.get("runId")).toBe(graphRunId);
          expect(currentUrl.searchParams.get("graphMode")).toBe("architecture");
          expect(currentUrl.searchParams.get("presentation")).toBe("graph");

          const endpoint = new URL(`/api/proxy/v1/evidence-graph/reviews/${graphRunId}`, appOrigin);
          const normalizeOriginAndPath = (url: URL) => {
            const pathname = url.pathname.endsWith("/") && url.pathname !== "/" ? url.pathname.slice(0, -1) : url.pathname;
            return `${url.origin}${pathname}`;
          };
          const expectedOriginAndPath = normalizeOriginAndPath(endpoint);
          const isGraphRequest = (request: Request) => {
            if (request.method() !== "GET") return false;
            let actual: URL;
            try {
              actual = new URL(request.url());
            } catch {
              return false;
            }
            return normalizeOriginAndPath(actual) === expectedOriginAndPath;
          };
          // Attach only the synthetic test receipt, not network bodies, credentials or query data.
          const receipt = {
            requests: 0, failedRequests: 0, httpStatus: null as number | null,
            nodeCount: null as number | null, hasSubmittedTopology: false,
          };
          const onRequest = (request: Request) => { if (isGraphRequest(request)) receipt.requests++; };
          const onRequestFailed = (request: Request) => { if (isGraphRequest(request)) receipt.failedRequests++; };
          page.on("request", onRequest);
          page.on("requestfailed", onRequestFailed);
          try {
            // Architecture mode needs an explicit load even on the scoped graph route.
            const load = page.getByRole("button", { name: "Load graph", exact: true });
            await expect(load).toBeEnabled();
            const [response] = await Promise.all([
              page.waitForResponse((response) => isGraphRequest(response.request()), { timeout: 30_000 }),
              load.click(),
            ]);
            receipt.httpStatus = response.status();
            expect(response.ok(), `browser graph request returned HTTP ${response.status()}`).toBe(true);
            const payload = await response.json().catch(() => null) as { nodes?: { label?: string }[] } | null;
            if (Array.isArray(payload?.nodes)) {
              receipt.nodeCount = payload.nodes.length;
              receipt.hasSubmittedTopology = payload.nodes.some((node) => node?.label === topologyLabel);
            }
            expect(receipt.hasSubmittedTopology, "browser graph response contains the submitted network node").toBe(true);

            const graph = page.getByTestId("graph-canvas-ready");
            await expect(graph.locator(".react-flow__node").filter({ hasText: topologyLabel }).first())
              .toBeVisible({ timeout: 60_000 });
            console.info("first-session-proof: graph-browser=passed");
          } finally {
            page.off("request", onRequest);
            page.off("requestfailed", onRequestFailed);
            await test.info().attach("first-session-browser-graph", { body: JSON.stringify(receipt), contentType: "application/json" });
          }
        });
      }

      const exportPhase = partial ? "review graph to export denial verified" : "review graph to Word download verified";
      await timed(exportPhase, async () => {
        if (partial) {
          const finalization = await finalizeArchReview(page, runId);
          expect(finalization.status(), "review-finalize: unexpected HTTP status").toBe(409);
          // Inline publication rolled back the conflicting findings. The server may only report that
          // the review cannot finalize from its terminal state, so re-read the no-seal receipt.
          await expect.poll(() => readReviewPublication(page, runId)).toMatchObject({
            httpStatus: 200, status: "Failed", hasGraphSnapshot: false, hasGoldenManifest: false,
          });
          // Match the exact GET used by the UI download button. A generic route 404 would not
          // prove that the downloadable review package was correctly gated.
          const exportResponse = await firstSessionHttp("review-export", () => page.request.get(`/api/proxy/v1/runs/${encodeURIComponent(runId)}/export/docx`, {
            headers: { "X-ArchLucid-Product-Line": "architecture" }, timeout: 90_000,
          }));
          expect(exportResponse.status(), "an unsealed review must not return a Word package").toBe(409);
          expect(hasFirstSessionProblem(await exportResponse.text(), "unsealed-export"), "unsealed-export").toBe(true);
          console.info("first-session-proof: conflict-export-denied=passed");
        } else {
          const exportsResponse = await firstSessionHttp("review-export-eligibility", () => page.request.get(
            `/api/proxy/v1/architecture/review/${encodeURIComponent(runId)}/exports`,
            { headers: { "X-ArchLucid-Product-Line": "architecture" }, timeout: 20_000 },
          ));
          expect(exportsResponse.ok(), `review-export-eligibility: HTTP ${exportsResponse.status()}`).toBe(true);

          await page.goto(`/architecture/reviews/${encodeURIComponent(runId)}`, { waitUntil: "domcontentloaded" });
          await expectFinalizedManifestLinkVisible(page, { runId, timeoutMs: 90_000 });
          await ensureBuyerDeliverablesSectionExpanded(page, runId);
          const exportButton = page.locator("#artifacts-exports").getByRole("button", {
            name: "Download architecture review report (DOCX)",
          });
          await expect(exportButton).toBeEnabled({ timeout: 60_000 });
          const [download] = await Promise.all([page.waitForEvent("download"), exportButton.click()]);
          expect(download.suggestedFilename()).toMatch(/\.docx$/i);
          const document = await readFile(await download.path());
          const documentXml = readMainWordDocument(document);
          expect(await page.evaluate(wordDocumentContainsReviewTitle, { documentXml, expectedName: wordExportReviewName }),
            "the downloaded Word report must name the review created by this browser session").toBe(true);
          console.info("first-session-proof: complete-export=passed");
        }
      });
    });
  }
});
