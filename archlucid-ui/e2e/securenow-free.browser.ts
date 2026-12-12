/** Browser integration with fixture responses, not proof of deployed API authorization. */
import fs from "node:fs/promises";

import { expect, test } from "@playwright/test";

import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";

import { registerScreenshotSuiteProxyRoutes } from "./helpers/register-operator-api-routes";
import {
  createSecureNowFreeEntryWalkthrough,
  createSecureNowFreeRetryWalkthrough,
  createSecureNowFreeWalkthrough,
} from "./helpers/securenow-free-walkthrough";

const snapshotId = "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2";
const mermaid = 'flowchart LR\n  web["Recorded web service"] --> store["Recorded storage"]';
const assessment = {
  snapshotId,
  capturedUtc: "2026-12-01T12:30:00Z",
  captureStatus: "Partial",
  hasCaptureGaps: true,
  observedReachability: "notAssessed",
  page: 1, pageSize: 50, totalCount: 1, hasMore: false,
  items: [{
    publicIpResourceId: "/subscriptions/example/providers/Microsoft.Network/publicIPAddresses/fixture",
    ipAddress: "192.0.2.1",
    attachmentStatus: "attached",
    attachedResourceId: "/subscriptions/example/providers/Microsoft.Network/networkInterfaces/fixture",
    intendedReachability: "restrictiveControlPresent",
    evidence: [{
      resourceRowId: "bce746ab-8293-49ce-9a86-2d97e8b85969",
      kind: "inboundDenyRulePresent", provenance: "ObservedFact",
    }],
  }],
};

test.beforeEach(async ({ page, baseURL }) => {
  await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! }]);
  await page.addInitScript(() => {
    localStorage.setItem("hasSeenOnboarding", "true");
    localStorage.setItem("archlucid-onboarding-tour-completed", "1");
  });
  await registerScreenshotSuiteProxyRoutes(page);
  await page.route("**/api/proxy/v1/securenow/free/public-ip-assessment/**", async (route) => {
    const url = new URL(route.request().url());
    expect(url.pathname).toBe(`/api/proxy/v1/securenow/free/public-ip-assessment/${snapshotId}`);
    expect(url.searchParams.get("page")).toBe("1");
    expect(url.searchParams.get("pageSize")).toBe("50");
    await route.fulfill({ json: assessment, headers: { "Cache-Control": "no-store" } });
  });
});

test("shows cited IP limitations, renders the full diagram and downloads the same source", async ({ page }, testInfo) => {
  const walkthrough = await createSecureNowFreeWalkthrough(page, testInfo);
  const diagramRequests: string[] = [];
  await page.route("**/api/proxy/v1/securenow/free/architecture-diagram/**", async (route) => {
    diagramRequests.push(route.request().url());
    await route.fulfill({ contentType: "text/x-mermaid", body: mermaid, headers: { "Cache-Control": "no-store" } });
  });
  await page.goto(`/security/public-ip-assessment?snapshotId=${snapshotId}`);
  await expect(page.getByRole("button", { name: "Change snapshot", exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: "Load assessment", exact: true })).toHaveCount(0);
  await expect(page.getByRole("table", { name: "Public IPs recorded in the inventory" })).toBeVisible();
  await expect(page.getByText("192.0.2.1", { exact: true })).toBeVisible();
  const summary = page.getByRole("region", { name: "Assessment summary" });
  await expect(summary.getByRole("heading", { name: "1 public IP recorded" })).toBeInViewport();
  await expect(summary.getByText(/Address 192\.0\.2\.1 has a recorded inbound deny rule/)).toBeInViewport();
  await expect(summary.getByText("Configuration assessed from an incomplete inventory.")).toBeInViewport();
  await expect(summary.getByText("Live reachability was not tested.", { exact: true })).toBeInViewport();
  await walkthrough?.capture("first-view");
  await expect(page.getByText("This assessment does not show whether the rule applies to the traffic or takes precedence.")).toBeVisible();
  await page.getByText("Technical justification", { exact: true }).click();
  await expect(page.getByText(/whether that rule matches this IP's traffic or takes precedence/)).toBeVisible();
  await expect(page.getByText(/Observed reachability remains not assessed/)).toBeVisible();
  await page.getByText("Evidence references (1)", { exact: true }).click();
  const evidenceReference = page.getByText(assessment.items[0]!.evidence[0]!.resourceRowId, { exact: true });
  await expect(evidenceReference).toBeVisible();
  if (walkthrough) {
    await evidenceReference.scrollIntoViewIfNeeded();
    await walkthrough.capture("evidence");
  }
  expect(diagramRequests).toHaveLength(0);
  await page.getByRole("button", { name: "View recorded architecture", exact: true }).click();
  await expect(page.getByTestId("architecture-diagram-svg-host").locator("svg")).toBeVisible();
  const diagram = page.getByRole("region", { name: "Recorded architecture" });
  await expect(diagram.getByText(/Shows resources and connections recorded in this snapshot/)).toBeVisible();
  await expect(diagram.getByText(/Live reachability was not tested/)).toBeVisible();
  await expect(page.getByText(/This snapshot has capture gaps; resources or connections may be missing/)).toBeVisible();
  if (walkthrough) {
    await page.getByTestId("architecture-diagram-svg-host").scrollIntoViewIfNeeded();
    await walkthrough.capture("diagram");
  }
  const downloadEvent = page.waitForEvent("download");
  await page.getByRole("button", { name: "Download recorded architecture", exact: true }).click();
  const download = await downloadEvent;
  expect(download.suggestedFilename()).toBe(`architecture-${snapshotId}.mmd`);
  expect(await fs.readFile((await download.path())!, "utf8")).toBe(mermaid);
  expect(diagramRequests).toHaveLength(2);
  for (const value of diagramRequests) {
    const url = new URL(value);
    expect(url.pathname).toBe(`/api/proxy/v1/securenow/free/architecture-diagram/${snapshotId}`);
    expect(url.search).toBe("");
  }
  await walkthrough?.finish();
});

test("distinguishes zero recorded IPs from a complete inventory or a reachability verdict", async ({ page }) => {
  await page.route("**/api/proxy/v1/securenow/free/public-ip-assessment/**", (route) =>
    route.fulfill({ json: { ...assessment, totalCount: 0, items: [] } }),
  );
  await page.goto(`/security/public-ip-assessment?snapshotId=${snapshotId}`);
  const summary = page.getByRole("region", { name: "Assessment summary" });
  await expect(summary.getByRole("heading", { name: "No public IPs recorded in this capture" })).toBeVisible();
  await expect(summary.getByText("Configuration assessed from an incomplete inventory.")).toBeVisible();
  await expect(summary.getByText("Live reachability was not tested.", { exact: true })).toBeVisible();
  await expect(page.getByText(/This does not establish that the environment has none/)).toBeVisible();
  await expect(page.getByRole("table", { name: "Public IPs recorded in the inventory" })).toHaveCount(0);
});

test("loads the selected snapshot only after a valid ID is submitted on first use", { tag: "@cw-entry" }, async ({ page }, testInfo) => {
  const walkthrough = await createSecureNowFreeEntryWalkthrough(page, testInfo, "with-snapshot");
  const endpoint = "/api/proxy/v1/securenow/free/public-ip-assessment";
  const requests: { method: string; pathname: string; page: string | null; pageSize: string | null }[] = [];
  page.on("request", (request) => {
    const { pathname, searchParams } = new URL(request.url());
    if (pathname === endpoint || pathname.startsWith(`${endpoint}/`)) {
      requests.push({
        method: request.method(), pathname,
        page: searchParams.get("page"), pageSize: searchParams.get("pageSize"),
      });
    }
  });

  await page.goto("/security/public-ip-assessment");
  const assessmentPage = page.getByTestId("securenow-free-public-ip-assessment");
  const input = assessmentPage.getByRole("textbox", { name: "Snapshot ID" });
  const load = assessmentPage.getByRole("button", { name: "Load assessment", exact: true });
  const results = assessmentPage.getByRole("region", { name: "Assessment results" });
  await expect(input).toHaveValue("");
  await expect(load).toBeDisabled();
  await walkthrough?.capture("entry");
  await input.press("Enter");
  expect(requests).toEqual([]);

  await input.fill("not-a-snapshot-id");
  await expect(input).toHaveAttribute("aria-invalid", "true");
  await expect(assessmentPage.getByText("Enter a valid snapshot ID in UUID format.", { exact: true })).toBeVisible();
  await expect(load).toBeDisabled();
  await input.press("Enter");
  await expect(results).toHaveCount(0);
  expect(requests).toEqual([]);

  await input.fill(snapshotId);
  await expect(input).toHaveAttribute("aria-invalid", "false");
  await expect(load).toBeEnabled();
  await expect(results).toHaveCount(0);
  expect(requests).toEqual([]);
  await load.click();

  await expect(results.getByRole("heading", { name: "1 public IP recorded" })).toBeVisible();
  const table = results.getByRole("table", { name: "Public IPs recorded in the inventory" });
  await expect(table.getByText(assessment.items[0]!.ipAddress, { exact: true })).toBeVisible();
  if (walkthrough) {
    await expect(results.getByRole("heading", { name: "1 public IP recorded" })).toBeInViewport();
    await expect(results.getByText("Live reachability was not tested.", { exact: true })).toBeInViewport();
    await walkthrough.capture("result");
  }
  await table.getByText("Evidence references (1)", { exact: true }).click();
  await expect(table.getByText(assessment.items[0]!.evidence[0]!.resourceRowId, { exact: true })).toBeVisible();
  expect(requests).toEqual([{ method: "GET", pathname: `${endpoint}/${snapshotId}`, page: "1", pageSize: "50" }]);
  await walkthrough?.finish();
});

test("explains the prerequisite when no snapshot ID is available on first use", { tag: "@cw-entry" }, async ({ page }, testInfo) => {
  const walkthrough = await createSecureNowFreeEntryWalkthrough(page, testInfo, "without-snapshot");
  const assessmentRequests: string[] = [];
  page.on("request", (request) => {
    const pathname = new URL(request.url()).pathname;
    const endpoint = "/api/proxy/v1/securenow/free/public-ip-assessment";
    if (pathname === endpoint || pathname.startsWith(`${endpoint}/`)) assessmentRequests.push(pathname);
  });
  await page.goto("/security/public-ip-assessment");
  await expect(page.getByRole("heading", { name: "Public IP assessment", exact: true })).toBeInViewport();
  const assessmentPage = page.getByTestId("securenow-free-public-ip-assessment");
  const input = assessmentPage.getByRole("textbox", { name: "Snapshot ID", exact: true });
  const load = assessmentPage.getByRole("button", { name: "Load assessment", exact: true });
  const hint = "Use an existing Azure inventory snapshot ID from this workspace and project.";
  await expect(input).toHaveValue("");
  await expect(input).toHaveAccessibleDescription(hint);
  await expect(assessmentPage.getByText(hint, { exact: true })).toBeInViewport();
  await expect(load).toBeDisabled();
  await expect(assessmentPage.getByRole("region", { name: "Assessment results" })).toHaveCount(0);
  await walkthrough?.capture("entry");
  expect(assessmentRequests).toEqual([]);
  await walkthrough?.finish();
});

test("keeps assessment results hidden after a failed load and recovers the same snapshot on retry", async ({ page }, testInfo) => {
  const walkthrough = await createSecureNowFreeRetryWalkthrough(page, testInfo);
  const requests: string[] = [];
  await page.route("**/api/proxy/v1/securenow/free/public-ip-assessment/**", async (route) => {
    expect(route.request().method()).toBe("GET");
    const url = new URL(route.request().url());
    expect(url.pathname).toBe(`/api/proxy/v1/securenow/free/public-ip-assessment/${snapshotId}`);
    requests.push(url.pathname + url.search);
    if (requests.length !== 1) {
      await route.fallback();
      return;
    }
    await route.fulfill({
      status: 503,
      contentType: "application/problem+json",
      headers: { "Cache-Control": "no-store" },
      json: { status: 503, title: "Service Unavailable", detail: "fixture upstream diagnostic" },
    });
  });

  await page.goto(`/security/public-ip-assessment?snapshotId=${snapshotId}`);
  const assessmentPage = page.getByTestId("securenow-free-public-ip-assessment");
  const error = assessmentPage.getByRole("alert");
  const retry = assessmentPage.getByRole("button", { name: "Retry assessment", exact: true });
  const results = assessmentPage.getByRole("region", { name: "Assessment results" });
  await expect(error).toHaveText("SecureNow couldn’t load the assessment. Try again.");
  await expect(retry).toBeEnabled();
  await expect(results).toHaveCount(0);
  await expect(assessmentPage.getByText("No public IP addresses recorded", { exact: true })).toHaveCount(0);
  await expect(assessmentPage.getByRole("button", { name: "View recorded architecture", exact: true })).toHaveCount(0);
  await expect(assessmentPage.getByText("fixture upstream diagnostic")).toHaveCount(0);
  expect(requests).toHaveLength(1);
  await walkthrough?.capture("load-failed");

  await retry.click();
  await expect(error).toHaveCount(0);
  await expect(retry).toHaveCount(0);
  await expect(assessmentPage.getByRole("button", { name: "Change snapshot", exact: true })).toBeVisible();
  await expect(results.getByRole("heading", { name: "1 public IP recorded" })).toBeVisible();
  const table = results.getByRole("table", { name: "Public IPs recorded in the inventory" });
  await expect(table.getByText(assessment.items[0]!.ipAddress, { exact: true })).toBeVisible();
  await table.getByText("Evidence references (1)", { exact: true }).click();
  await expect(table.getByText(assessment.items[0]!.evidence[0]!.resourceRowId, { exact: true })).toBeVisible();
  expect(requests).toEqual([requests[0], requests[0]]);
  if (walkthrough) {
    await results.getByRole("heading", { name: "1 public IP recorded" }).scrollIntoViewIfNeeded();
    await walkthrough.capture("recovered");
  }
  await walkthrough?.finish();
});

test("removes a rendered diagram when reopening receives a revoked-grant response", async ({ page }) => {
  let granted = true;
  await page.route("**/api/proxy/v1/securenow/free/architecture-diagram/**", async (route) => {
    if (granted) {
      await route.fulfill({ contentType: "text/x-mermaid", body: mermaid });
    } else {
      await route.fulfill({ status: 404, contentType: "application/problem+json", body: JSON.stringify({
        status: 404, title: "Not Found", detail: "private upstream diagnostic must stay hidden",
      }), headers: { "Cache-Control": "no-store" } });
    }
  });
  await page.goto(`/security/public-ip-assessment?snapshotId=${snapshotId}`);
  await page.getByRole("button", { name: "View recorded architecture", exact: true }).click();
  await expect(page.getByTestId("architecture-diagram-svg-host").locator("svg")).toBeVisible();
  granted = false;
  await page.getByRole("button", { name: "Hide recorded architecture", exact: true }).click();
  await page.getByRole("button", { name: "View recorded architecture", exact: true }).click();
  await expect(page.getByRole("alert").filter({ hasText: "unavailable for this snapshot and scope" })).toBeVisible();
  await expect(page.getByTestId("architecture-diagram-svg-host")).toHaveCount(0);
  await expect(page.getByText("private upstream diagnostic must stay hidden")).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Retry diagram", exact: true })).toBeVisible();
});

test("keeps cited public IP evidence available with the diagram flag off @ip-only", async ({ page }) => {
  const diagramRequests: string[] = [];
  page.on("request", (request) => {
    const pathname = new URL(request.url()).pathname;
    if (
      pathname === "/api/proxy/v1/securenow/free/architecture-diagram" ||
      pathname.startsWith("/api/proxy/v1/securenow/free/architecture-diagram/")
    ) {
      diagramRequests.push(request.url());
    }
  });

  await page.goto(`/security/public-ip-assessment?snapshotId=${snapshotId}`);
  const table = page.getByRole("table", { name: "Public IPs recorded in the inventory" });
  await expect(table.getByText("192.0.2.1", { exact: true })).toBeVisible();
  await table.getByText("Evidence references (1)", { exact: true }).click();
  await expect(table.getByText(assessment.items[0]!.evidence[0]!.resourceRowId, { exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: /(?:view|download) recorded architecture/i })).toHaveCount(0);
  expect(diagramRequests).toEqual([]);
});
