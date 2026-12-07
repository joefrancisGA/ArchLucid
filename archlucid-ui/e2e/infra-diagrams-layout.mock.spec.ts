/**
 * Mock-backed legibility ratchet for Inventory diagrams mermaid viewport (IDL-06, IDH-03).
 */
import { expect, test } from "@playwright/test";
import type { TestInfo } from "@playwright/test";

import { MERMAID_MIN_LEGIBLE_LABEL_FONT_PX } from "@/lib/help/help-mermaid";
import { SECURENOW_QUESTION_QUEUE_EMPTY_FILTER } from "@/lib/product-line/securenow-question-queue-empty-copy";

import {
  elevenVnetChainLegacyRenderResponse,
  elevenVnetOwnerForestRenderResponse,
  elevenVnetPeerGridRenderResponse,
  elevenVnetSparsePeeringMermaidOnlyRenderResponse,
} from "./fixtures/infra-diagrams-mermaid";

const releaseGateTag = "@release-gate";
const snapshotId = "22222222-2222-2222-2222-222222222222";
const minNodeHeightPx = MERMAID_MIN_LEGIBLE_LABEL_FONT_PX * 1.6;

async function commitZoomPercent(
  page: import("@playwright/test").Page,
  percent: number,
): Promise<void> {
  const zoomInput = page.getByTestId("architecture-diagram-zoom-input");
  await zoomInput.fill(String(percent));
  await zoomInput.press("Enter");
  await expect(zoomInput).toHaveValue(String(percent));
}

async function mockDiagramRoutes(
  page: import("@playwright/test").Page,
  renderResponse: ReturnType<typeof elevenVnetPeerGridRenderResponse>,
): Promise<void> {
  await page.route("**/api/proxy/v1/infra-evidence/snapshots**", async (route) => {
    const url = route.request().url();

    if (url.includes("/operator-inferred-connections")) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: "[]",
      });
      return;
    }

    if (url.includes("/mermaid/preview")) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          snapshotId,
          modes: [
            {
              mode: "executive",
              status: "Succeeded",
              nodeCount: renderResponse.metrics?.nodeCount ?? 0,
              edgeCount: renderResponse.metrics?.edgeCount ?? 0,
              mermaid: null,
              fallbackArtifacts: [],
            },
          ],
        }),
      });
      return;
    }

    if (url.includes("/mermaid")) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(renderResponse),
      });
      return;
    }

    // Deep-link snapshotId paints the canvas only after a chosen subscription filter.
    // Without subscriptionId the workbench resolves the filter to "all", which is not chosen.
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        items: [
          {
            snapshotId,
            subscriptionId: "sub-1",
            subscriptionName: "sub",
            capturedUtc: "2026-09-10T13:45:35Z",
            captureStatus: 1,
            resourceCount: 889,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 50,
        hasMore: false,
      }),
    });
  });
}

test.describe(`infra-diagrams-layout (${releaseGateTag})`, { tag: [releaseGateTag] }, () => {
  test.setTimeout(120_000);

  test("peer grid is legible, centered, and honest at default zoom", async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1400 });
    await mockDiagramRoutes(page, elevenVnetPeerGridRenderResponse());

    await page.goto(
      `/governance/infrastructure/diagrams?snapshotId=${snapshotId}&mermaidMode=executive`,
      { waitUntil: "domcontentloaded" },
    );

    await page.waitForSelector('[data-testid="architecture-diagram-svg-host"] svg', { timeout: 120_000 });
    await page.waitForTimeout(1500);

    const metrics = await page.evaluate((minHeight) => {
      const viewport = document.querySelector('[data-testid="architecture-diagram-viewport"]');
      const camera = document.querySelector('[data-testid="architecture-diagram-camera"]');
      const controls = document.querySelector('[data-testid="architecture-diagram-viewport-controls"]');
      const svg = document.querySelector('[data-testid="architecture-diagram-svg-host"] svg');

      if (viewport === null || camera === null || controls === null || !(svg instanceof SVGSVGElement)) {
        return null;
      }

      const viewportRect = viewport.getBoundingClientRect();
      const controlsRect = controls.getBoundingClientRect();
      const svgRect = svg.getBoundingClientRect();
      const nodes = [...svg.querySelectorAll("g.node")].map((node) => {
        const rect = node.getBoundingClientRect();
        return { x: rect.x, y: rect.y, w: rect.width, h: rect.height };
      });
      const sortedByRow = [...nodes].sort((left, right) => left.y - right.y || left.x - right.x);
      const rowTolerance = Math.max(8, (sortedByRow[0]?.h ?? 0) * 0.35);
      const firstRow = sortedByRow.filter((node) => Math.abs(node.y - (sortedByRow[0]?.y ?? 0)) <= rowTolerance);
      firstRow.sort((left, right) => left.x - right.x);
      const horizontalGaps: number[] = [];

      for (let index = 1; index < firstRow.length; index += 1) {
        horizontalGaps.push(firstRow[index]!.x - (firstRow[index - 1]!.x + firstRow[index - 1]!.w));
      }

      const minX = nodes.reduce((acc, node) => Math.min(acc, node.x), Number.POSITIVE_INFINITY);
      const maxX = nodes.reduce((acc, node) => Math.max(acc, node.x + node.w), Number.NEGATIVE_INFINITY);
      const minY = nodes.reduce((acc, node) => Math.min(acc, node.y), Number.POSITIVE_INFINITY);
      const maxY = nodes.reduce((acc, node) => Math.max(acc, node.y + node.h), Number.NEGATIVE_INFINITY);
      const viewBox = svg.getAttribute("viewBox");
      const viewBoxParts = (viewBox ?? "").trim().split(/[\s,]+/u).map((part) => Number.parseFloat(part));
      const viewBoxWidth = viewBoxParts.length === 4 ? viewBoxParts[2]! : Number.NaN;
      const viewBoxHeight = viewBoxParts.length === 4 ? viewBoxParts[3]! : Number.NaN;
      const zoomPercent = Number.parseInt(
        (document.querySelector('[data-testid="architecture-diagram-zoom-input"]') as HTMLInputElement | null)?.value ?? "100",
        10,
      );

      return {
        nodeCount: nodes.length,
        minNodeHeight: nodes.reduce((acc, node) => Math.min(acc, node.h), Number.POSITIVE_INFINITY),
        widthSpanRatio: (maxX - minX) / viewportRect.width,
        heightSpanRatio: (maxY - minY) / viewportRect.height,
        maxHorizontalGapRatio:
          horizontalGaps.length === 0
            ? 0
            : Math.max(...horizontalGaps) / Math.max(1, firstRow[0]?.w ?? 1),
        viewBoxWidthRatio: Number.isFinite(viewBoxWidth) ? viewBoxWidth / Math.max(1, svgRect.width) : Number.NaN,
        viewBoxHeightRatio: Number.isFinite(viewBoxHeight) ? viewBoxHeight / Math.max(1, svgRect.height) : Number.NaN,
        zoomPercent,
        allInsideSvg:
          nodes.every(
            (node) =>
              node.x >= svgRect.x
              && node.y >= svgRect.y
              && node.x + node.w <= svgRect.x + svgRect.width
              && node.y + node.h <= svgRect.y + svgRect.height,
          ),
        // Mermaid layout-only `~~~` spacers still emit `g.edgePaths path` with stroke-width 0.
        edgePathCount: [...svg.querySelectorAll("g.edgePaths path")].filter((path) => {
          const style = window.getComputedStyle(path);
          const strokeWidth = Number.parseFloat(style.strokeWidth || "0");
          const opacity = Number.parseFloat(style.strokeOpacity || style.opacity || "1");

          return style.display !== "none" && style.visibility !== "hidden" && strokeWidth > 0 && opacity > 0;
        }).length,
        outlineEdgeRows:
          document.querySelector('[data-testid="infra-diagrams-outline-edges-panel"] tbody')?.querySelectorAll("tr")
            .length ?? 0,
        outlineNodesPanelVisible:
          document.querySelector('[data-testid="infra-diagrams-outline-nodes-panel"]') !== null,
        honeyNodeFillCount: [...svg.querySelectorAll("g.node rect, g.node .node-card")].filter((rect) => {
          const fill = rect.getAttribute("fill") ?? window.getComputedStyle(rect).fill;

          return fill.toLowerCase() === "#d4a84b" || fill.toLowerCase() === "rgb(212, 168, 75)";
        }).length,
        chrome: {
          cameraIsDescendant: viewport.contains(camera),
          controlsOutsideCamera: !camera.contains(controls),
          // Overlay chrome is inside the bordered viewport. Stacked chrome
          // (inventory workbench) sits immediately above that frame in the
          // same column so a wide SVG cannot scroll it off-screen.
          controlsVisibleInFrame:
            controlsRect.left >= viewportRect.left - 1
            && controlsRect.right <= viewportRect.right + 1
            && (
              (
                controlsRect.top >= viewportRect.top - 1
                && controlsRect.bottom <= viewportRect.bottom + 1
              )
              || (
                controlsRect.bottom <= viewportRect.top + 8
                && controlsRect.bottom >= viewportRect.top - 96
              )
            ),
        },
      };
    }, minNodeHeightPx);

    expect(metrics).not.toBeNull();
    expect(metrics?.nodeCount).toBe(11);
    expect(metrics?.minNodeHeight).toBeGreaterThanOrEqual(minNodeHeightPx);
    expect(metrics?.widthSpanRatio).toBeGreaterThanOrEqual(0.5);
    expect(metrics?.heightSpanRatio).toBeLessThanOrEqual(0.85);
    expect(metrics?.maxHorizontalGapRatio).toBeLessThanOrEqual(0.75);
    expect(metrics?.viewBoxWidthRatio).toBeLessThanOrEqual(1.25);
    expect(metrics?.viewBoxHeightRatio).toBeLessThanOrEqual(1.25);
    expect(metrics?.zoomPercent).toBeGreaterThanOrEqual(80);
    expect(metrics?.allInsideSvg).toBe(true);
    expect(metrics?.edgePathCount).toBe(0);
    expect(metrics?.outlineEdgeRows).toBe(0);
    expect(metrics?.outlineNodesPanelVisible).toBe(false);
    expect(metrics?.honeyNodeFillCount).toBe(0);
    expect(metrics?.chrome?.cameraIsDescendant).toBe(true);
    expect(metrics?.chrome?.controlsOutsideCamera).toBe(true);
    expect(metrics?.chrome?.controlsVisibleInFrame).toBe(true);
  });

  test("legacy chain uses scroll instead of unreadable shrink at default zoom", async ({ page }) => {
    await mockDiagramRoutes(page, elevenVnetChainLegacyRenderResponse());

    await page.goto(
      `/governance/infrastructure/diagrams?snapshotId=${snapshotId}&mermaidMode=executive`,
      { waitUntil: "domcontentloaded" },
    );

    await page.waitForSelector('[data-testid="architecture-diagram-svg-host"] svg', { timeout: 120_000 });
    await page.waitForTimeout(1500);

    const metrics = await page.evaluate((minHeight) => {
      const camera = document.querySelector('[data-testid="architecture-diagram-camera"]');

      if (camera === null) {
        return null;
      }

      const nodes = [...document.querySelectorAll("g.node")].map((node) => node.getBoundingClientRect().height);
      const minNodeHeight = nodes.reduce((acc, height) => Math.min(acc, height), Number.POSITIVE_INFINITY);

      return {
        minNodeHeight,
        scrollHeight: camera.scrollHeight,
        clientHeight: camera.clientHeight,
      };
    }, minNodeHeightPx);

    expect(metrics).not.toBeNull();
    expect(metrics?.minNodeHeight).toBeGreaterThanOrEqual(minNodeHeightPx);
    expect(metrics?.scrollHeight).toBeGreaterThan(metrics?.clientHeight ?? 0);
  });

  test("owner peering forest is a compact inventory-forest canvas at 100 percent zoom", async ({ page }, testInfo: TestInfo) => {
    await page.setViewportSize({ width: 1440, height: 1400 });
    await mockDiagramRoutes(page, elevenVnetOwnerForestRenderResponse());

    await page.goto(
      `/governance/infrastructure/diagrams?snapshotId=${snapshotId}&mermaidMode=executive`,
      { waitUntil: "domcontentloaded" },
    );

    await page.waitForSelector('[data-testid="architecture-diagram-svg-host"] svg', { timeout: 120_000 });
    await page.waitForTimeout(1500);
    await commitZoomPercent(page, 100);

    const metrics = await page.evaluate((minHeight) => {
      const viewport = document.querySelector('[data-testid="architecture-diagram-viewport"]');
      const camera = document.querySelector('[data-testid="architecture-diagram-camera"]');
      const svg = document.querySelector('[data-testid="architecture-diagram-svg-host"] svg');

      if (viewport === null || camera === null || !(svg instanceof SVGSVGElement)) {
        return null;
      }

      const mapLocalBBox = (element: SVGGraphicsElement): { x: number; y: number; w: number; h: number } | null => {
        const local = element.getBBox();
        const elementScreenCtm = element.getScreenCTM();
        const svgScreenCtm = svg.getScreenCTM();

        if (elementScreenCtm === null || svgScreenCtm === null) {
          return null;
        }

        const toSvg = svgScreenCtm.inverse().multiply(elementScreenCtm);
        const corners: Array<readonly [number, number]> = [
          [local.x, local.y],
          [local.x + local.width, local.y],
          [local.x, local.y + local.height],
          [local.x + local.width, local.y + local.height],
        ];
        let minX = Number.POSITIVE_INFINITY;
        let minY = Number.POSITIVE_INFINITY;
        let maxX = Number.NEGATIVE_INFINITY;
        let maxY = Number.NEGATIVE_INFINITY;

        for (const [x, y] of corners) {
          const point = svg.createSVGPoint();
          point.x = x;
          point.y = y;
          const mapped = point.matrixTransform(toSvg);
          minX = Math.min(minX, mapped.x);
          minY = Math.min(minY, mapped.y);
          maxX = Math.max(maxX, mapped.x);
          maxY = Math.max(maxY, mapped.y);
        }

        if (!Number.isFinite(minX) || maxX <= minX || maxY <= minY) {
          return null;
        }

        return { x: minX, y: minY, w: maxX - minX, h: maxY - minY };
      };

      const viewportRect = viewport.getBoundingClientRect();
      const nodeElements = [...svg.querySelectorAll("g.node")];
      const nodeRects = nodeElements.map((node) => {
        const rect = node.getBoundingClientRect();
        return { x: rect.x, y: rect.y, w: rect.width, h: rect.height };
      });
      const visibleNodeCount = nodeRects.filter((node) => {
        const intersectionW = Math.max(
          0,
          Math.min(node.x + node.w, viewportRect.right) - Math.max(node.x, viewportRect.left),
        );
        const intersectionH = Math.max(
          0,
          Math.min(node.y + node.h, viewportRect.bottom) - Math.max(node.y, viewportRect.top),
        );
        const intersectionArea = intersectionW * intersectionH;
        const nodeArea = node.w * node.h;

        return nodeArea > 0 && intersectionArea / nodeArea >= 0.5;
      }).length;

      const mappedBoxes = nodeElements.flatMap((node) => {
        if (!(node instanceof SVGGraphicsElement)) {
          return [];
        }

        const mapped = mapLocalBBox(node);

        return mapped === null ? [] : [mapped];
      });
      const union = mappedBoxes.reduce(
        (acc, box) => ({
          minX: Math.min(acc.minX, box.x),
          minY: Math.min(acc.minY, box.y),
          maxX: Math.max(acc.maxX, box.x + box.w),
          maxY: Math.max(acc.maxY, box.y + box.h),
        }),
        {
          minX: Number.POSITIVE_INFINITY,
          minY: Number.POSITIVE_INFINITY,
          maxX: Number.NEGATIVE_INFINITY,
          maxY: Number.NEGATIVE_INFINITY,
        },
      );
      const mappedUnionWidth = union.maxX - union.minX;
      const mappedUnionHeight = union.maxY - union.minY;
      const viewBoxParts = (svg.getAttribute("viewBox") ?? "0 0 0 0").trim().split(/[\s,]+/u).map(Number.parseFloat);
      const viewBoxWidth = viewBoxParts[2] ?? 0;
      const viewBoxHeight = viewBoxParts[3] ?? 0;
      const viewBoxAspect = viewBoxHeight > 0 ? viewBoxWidth / viewBoxHeight : Number.POSITIVE_INFINITY;

      const peeringPairs: Array<{ distance: number; threshold: number }> = [];
      const rowTolerance = Math.max(8, (nodeRects[0]?.h ?? 0) * 0.35);
      const sortedByRow = [...nodeRects].sort((left, right) => left.y - right.y || left.x - right.x);
      const firstRow = sortedByRow.filter((node) => Math.abs(node.y - (sortedByRow[0]?.y ?? 0)) <= rowTolerance);
      firstRow.sort((left, right) => left.x - right.x);

      for (let index = 1; index < firstRow.length; index += 1) {
        const left = firstRow[index - 1]!;
        const right = firstRow[index]!;
        const distance = Math.hypot(
          left.x + left.w / 2 - (right.x + right.w / 2),
          left.y + left.h / 2 - (right.y + right.h / 2),
        );
        const threshold = 2 * Math.max(left.w, right.w);
        peeringPairs.push({ distance, threshold });
      }

      const zoomPercent = Number.parseInt(
        (document.querySelector('[data-testid="architecture-diagram-zoom-input"]') as HTMLInputElement | null)?.value
          ?? "100",
        10,
      );
      const viewBoxToUnionWidthRatio = mappedUnionWidth > 0 ? viewBoxWidth / mappedUnionWidth : Number.NaN;
      const viewBoxToUnionHeightRatio = mappedUnionHeight > 0 ? viewBoxHeight / mappedUnionHeight : Number.NaN;

      return {
        nodeCount: nodeElements.length,
        visibleNodeCount,
        minNodeHeight: nodeRects.reduce((acc, node) => Math.min(acc, node.h), Number.POSITIVE_INFINITY),
        viewBoxAspect,
        viewBoxWidth,
        viewBoxHeight,
        mappedUnionWidth,
        mappedUnionHeight,
        viewBoxToUnionWidthRatio,
        viewBoxToUnionHeightRatio,
        zoomPercent,
        cameraScrollWidth: camera.scrollWidth,
        cameraClientWidth: camera.clientWidth,
        outlineEdgeRows:
          document.querySelector('[data-testid="infra-diagrams-outline-edges-panel"] tbody')?.querySelectorAll("tr")
            .length ?? 0,
        outlineNodesPanelVisible:
          document.querySelector('[data-testid="infra-diagrams-outline-nodes-panel"]') !== null,
        honeyNodeFillCount: [...svg.querySelectorAll("g.node rect, g.node .node-card")].filter((rect) => {
          const fill = rect.getAttribute("fill") ?? window.getComputedStyle(rect).fill;

          return fill.toLowerCase() === "#d4a84b" || fill.toLowerCase() === "rgb(212, 168, 75)";
        }).length,
        peeringPairCount: peeringPairs.length,
        peeringPairs,
        containsAlpack: svg.outerHTML.includes("alpack"),
      };
    }, minNodeHeightPx);

    if (metrics === null) {
      const svg = await page.locator('[data-testid="architecture-diagram-svg-host"] svg').first();
      await testInfo.attach("sparse-peering-svg.html", {
        body: await svg.evaluate((element) => element.outerHTML),
        contentType: "text/html",
      });
    }

    expect(metrics).not.toBeNull();

    if (metrics === null) {
      return;
    }

    try {
      expect(metrics.zoomPercent).toBe(100);
      expect(metrics.nodeCount).toBe(11);
      expect(metrics.visibleNodeCount).toBeGreaterThanOrEqual(8);
      expect(metrics.viewBoxToUnionWidthRatio).toBeLessThanOrEqual(1.2);
      expect(metrics.viewBoxToUnionHeightRatio).toBeLessThanOrEqual(1.2);
      expect(metrics.cameraScrollWidth).toBeLessThanOrEqual(metrics.cameraClientWidth + 2);
      expect(metrics.outlineEdgeRows).toBe(0);
      expect(metrics.outlineNodesPanelVisible).toBe(false);
      expect(metrics.honeyNodeFillCount).toBe(0);
      expect(metrics.minNodeHeight).toBeGreaterThanOrEqual(minNodeHeightPx);
      expect(metrics.containsAlpack).toBe(false);
      expect(metrics.peeringPairCount).toBeGreaterThanOrEqual(1);

      for (const pair of metrics.peeringPairs) {
        expect(pair.distance).toBeLessThanOrEqual(pair.threshold);
      }
    } catch (error) {
      const svg = await page.locator('[data-testid="architecture-diagram-svg-host"] svg').first();
      await testInfo.attach("sparse-peering-svg.html", {
        body: await svg.evaluate((element) => element.outerHTML),
        contentType: "text/html",
      });
      throw error;
    }
  });

  test("mermaid-only fail-soft owner forest still renders without crashing", async ({ page }) => {
    await mockDiagramRoutes(page, elevenVnetSparsePeeringMermaidOnlyRenderResponse());

    await page.goto(
      `/governance/infrastructure/diagrams?snapshotId=${snapshotId}&mermaidMode=executive`,
      { waitUntil: "domcontentloaded" },
    );

    await page.waitForSelector('[data-testid="architecture-diagram-svg-host"] svg', { timeout: 120_000 });
  });
});

test("keeps legacy question provenance and saved answers distinct after reload", {
  tag: "@cw-question-queue",
}, async ({ page }) => {
  const subscriptionId = "sub-1";
  const connectionId = "44444444-4444-4444-8444-444444444444";
  const resourceId = "/subscriptions/sub-1/resourceGroups/fixture/providers/Microsoft.DataFactory/factories/fixture";
  const questionRoot = `/api/proxy/v1/infra-evidence/snapshots/${snapshotId}`;
  const questionListPath = `${questionRoot}/questions`;
  const answerPath = `${questionListPath}/answer`;
  const confirmPath = `${questionRoot}/operator-inferred-connections/confirm`;
  const inferredQuestion = {
    snapshotId,
    subscriptionId,
    resourceId,
    questionKey: "unresolved-host@v1",
    scopeKind: "Resource",
    questionText: "Does the fixture factory connect to the inferred host?",
    answerCodes: ["Yes", "No", "NotSure"],
    evidenceFingerprint: "fixture-inferred-evidence",
    status: "Open",
  };
  const packQuestion = {
    snapshotId,
    subscriptionId,
    resourceId: null,
    questionKey: "subscription-ownership@v1",
    scopeKind: "Subscription",
    questionText: "Who owns this fixture subscription workload?",
    answerCodes: ["  Register  ", "Keep"],
    evidenceFingerprint: "fixture-pack-evidence",
    status: "Open",
  };
  const savedAnswer = {
    dispositionId: "55555555-5555-4555-8555-555555555555",
    status: "Answered",
    answerCode: "Register",
    reason: "Answered in the SecureNow subscription question queue.",
    expirationUtc: "2099-01-01T00:00:00Z",
    isExpired: false,
  };
  let connectionConfirmed = false;
  let packAnswered = false;
  const writes: string[] = [];

  await mockDiagramRoutes(page, elevenVnetPeerGridRenderResponse());
  await page.route(`**${questionRoot}/**`, async (route) => {
    const request = route.request();
    const requestPath = new URL(request.url()).pathname;
    if (request.method() === "POST") {
      writes.push(requestPath);
      if (requestPath === confirmPath) {
        connectionConfirmed = true;
        await route.fulfill({ status: 204 });
        return;
      }
      if (requestPath === answerPath) {
        packAnswered = true;
        await route.fulfill({ json: {
          ...packQuestion,
          ...savedAnswer,
          resourceId: "",
          source: "PolicyPack",
          updatedUtc: "2026-10-01T00:00:00Z",
          updatedByActorKey: "fixture-operator",
          auditEntries: [],
        } });
        return;
      }
      await route.fulfill({ status: 400, json: { detail: "Unexpected fixture write." } });
      return;
    }
    if (request.method() === "GET" && requestPath === questionListPath) {
      // The compiler lists inferred questions only while their connection is Proposed.
      await route.fulfill({ json: [
        ...(connectionConfirmed ? [] : [inferredQuestion]),
        packAnswered ? { ...packQuestion, ...savedAnswer } : packQuestion,
      ] });
      return;
    }
    if (request.method() === "GET" && requestPath === `${questionRoot}/operator-inferred-connections`) {
      await route.fulfill({ json: [{
        connectionId,
        snapshotId,
        fromArmId: resourceId,
        ruleName: "Unresolved host",
        status: connectionConfirmed ? "Confirmed" : "Proposed",
        source: "questionnaire",
      }] });
      return;
    }
    await route.fallback();
  });

  await page.goto(
    `/governance/infrastructure/diagrams?subscriptionId=${subscriptionId}&snapshotId=${snapshotId}&mermaidMode=executive`,
    { waitUntil: "domcontentloaded" },
  );
  const review = page.getByTestId("infra-diagrams-question-review");
  const bar = page.getByTestId("infra-diagrams-question-bar");
  const questionText = bar.getByTestId("infra-diagrams-question-text");
  const details = bar.getByTestId("infra-diagrams-question-details").locator("summary");
  const missingSource = bar.getByText("Source: Question source was not stored.", { exact: true });
  const inferredMatch = bar.getByText("Matched an inferred connection.", { exact: true });
  const save = bar.getByRole("button", { name: "Save answer", exact: true });
  const isQuestionList = (url: string) => new URL(url).pathname === questionListPath;

  await review.click();
  await expect(questionText).toHaveText(inferredQuestion.questionText);
  await details.click();
  await expect(missingSource).toBeVisible();
  await expect(inferredMatch).toBeVisible();

  await bar.getByRole("button", { name: "Yes", exact: true }).click();
  const [confirmation] = await Promise.all([
    page.waitForResponse((response) => new URL(response.url()).pathname === confirmPath
      && response.request().method() === "POST"),
    save.click(),
  ]);
  expect(confirmation.status()).toBe(204);
  expect(confirmation.request().postDataJSON()).toEqual({ connectionId });
  await expect(questionText).toHaveText(packQuestion.questionText);
  await expect(inferredMatch).toHaveCount(0);

  await bar.getByRole("button", { name: "Register (Register)", exact: true }).click();
  const [answer] = await Promise.all([
    page.waitForResponse((response) => new URL(response.url()).pathname === answerPath
      && response.request().method() === "POST"),
    save.click(),
  ]);
  expect(answer.ok()).toBe(true);
  expect(answer.request().postDataJSON()).toEqual({
    subscriptionId,
    resourceId: "",
    questionKey: packQuestion.questionKey,
    source: "PolicyPack",
    scopeKind: "Subscription",
    answerCode: "Register",
    reason: savedAnswer.reason,
    evidenceFingerprint: packQuestion.evidenceFingerprint,
  });
  expect(answer.request().postDataJSON()).not.toHaveProperty("answerText");
  const answerReadback = bar.getByTestId("infra-diagrams-question-answer");
  await expect(answerReadback).toContainText("Answer text was not stored.");

  const [reloadedQuestions] = await Promise.all([
    page.waitForResponse((response) => isQuestionList(response.url()) && response.request().method() === "GET"),
    page.reload({ waitUntil: "domcontentloaded" }),
  ]);
  expect(await reloadedQuestions.json()).toEqual([{ ...packQuestion, ...savedAnswer }]);
  await review.click();
  await expect(questionText).toHaveText(packQuestion.questionText);
  await expect(answerReadback).toContainText("Stored answer: Register");
  await expect(answerReadback).toContainText("Answer text was not stored.");
  await details.click();
  await expect(bar.getByTestId("infra-diagrams-question-disposition-status")).toHaveText("Answered");
  await expect(missingSource).toBeVisible();
  await expect(inferredMatch).toHaveCount(0);
  expect(writes).toEqual([confirmPath, answerPath]);

  await bar.getByRole("button", { name: "Open", exact: true }).click();
  await expect(questionText).toHaveCount(0);
  await expect(bar.getByText(/No (diagram question yet|questions match this filter)/)).toBeVisible();

  await bar.getByRole("button", { name: "Answered", exact: true }).click();
  await expect(questionText).toHaveText(packQuestion.questionText);
  await expect(bar.getByTestId("infra-diagrams-question-disposition-status")).toHaveText("Answered");
  await expect(answerReadback).toContainText("Stored answer: Register");
  await expect(inferredMatch).toHaveCount(0);
});

test("shows filter-miss guidance when the active status filter hides every question", {
  tag: "@cw-question-queue-filter-empty",
}, async ({ page }) => {
  const subscriptionId = "sub-1";
  const questionRoot = `/api/proxy/v1/infra-evidence/snapshots/${snapshotId}`;
  const questionListPath = `${questionRoot}/questions`;
  const openQuestion = {
    snapshotId,
    subscriptionId,
    resourceId: "/subscriptions/sub-1/resourceGroups/fixture/providers/Microsoft.DataFactory/factories/fixture",
    questionKey: "subscription-ownership@v1",
    scopeKind: "Subscription",
    questionText: "Who owns this fixture subscription workload?",
    answerCodes: ["Register", "Keep"],
    evidenceFingerprint: "fixture-pack-evidence",
    status: "Open",
  };

  await mockDiagramRoutes(page, elevenVnetPeerGridRenderResponse());
  await page.route(`**${questionRoot}/**`, async (route) => {
    const request = route.request();
    const requestPath = new URL(request.url()).pathname;
    if (request.method() === "GET" && requestPath === questionListPath) {
      await route.fulfill({ json: [openQuestion] });
      return;
    }
    await route.fallback();
  });

  await page.goto(
    `/governance/infrastructure/diagrams?subscriptionId=${subscriptionId}&snapshotId=${snapshotId}&mermaidMode=executive`,
    { waitUntil: "domcontentloaded" },
  );

  const review = page.getByTestId("infra-diagrams-question-review");
  const bar = page.getByTestId("infra-diagrams-question-bar");

  await review.click();
  await expect(bar.getByTestId("infra-diagrams-question-text")).toHaveText(openQuestion.questionText);
  await bar.getByTestId("infra-diagrams-question-details").locator("summary").click();
  await bar.getByRole("button", { name: "Dismissed", exact: true }).click();
  await expect(bar.getByText(SECURENOW_QUESTION_QUEUE_EMPTY_FILTER)).toBeVisible();
});

test("shows filter-miss guidance when the active status filter hides every question", {
  tag: "@cw-question-queue-filter-empty",
}, async ({ page }) => {
  const subscriptionId = "sub-1";
  const questionRoot = `/api/proxy/v1/infra-evidence/snapshots/${snapshotId}`;
  const questionListPath = `${questionRoot}/questions`;
  const openQuestion = {
    snapshotId,
    subscriptionId,
    resourceId: "/subscriptions/sub-1/resourceGroups/fixture/providers/Microsoft.DataFactory/factories/fixture",
    questionKey: "subscription-ownership@v1",
    scopeKind: "Subscription",
    questionText: "Who owns this fixture subscription workload?",
    answerCodes: ["Register", "Keep"],
    evidenceFingerprint: "fixture-pack-evidence",
    status: "Open",
  };

  await mockDiagramRoutes(page, elevenVnetPeerGridRenderResponse());
  await page.route(`**${questionRoot}/**`, async (route) => {
    const request = route.request();
    const requestPath = new URL(request.url()).pathname;
    if (request.method() === "GET" && requestPath === questionListPath) {
      await route.fulfill({ json: [openQuestion] });
      return;
    }
    await route.fallback();
  });

  await page.goto(
    `/governance/infrastructure/diagrams?subscriptionId=${subscriptionId}&snapshotId=${snapshotId}&mermaidMode=executive`,
    { waitUntil: "domcontentloaded" },
  );

  const review = page.getByTestId("infra-diagrams-question-review");
  const bar = page.getByTestId("infra-diagrams-question-bar");

  await review.click();
  await expect(bar.getByTestId("infra-diagrams-question-text")).toHaveText(openQuestion.questionText);
  await bar.getByTestId("infra-diagrams-question-details").locator("summary").click();
  await bar.getByRole("button", { name: "Dismissed", exact: true }).click();
  await expect(bar.getByText(SECURENOW_QUESTION_QUEUE_EMPTY_FILTER)).toBeVisible();
});
