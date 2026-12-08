/**
 * Architecture diagrams workbench: FND-115 contradiction report when runId + snapshot resource coverage align.
 */
import { expect, test } from "@playwright/test";

import { elevenVnetPeerGridRenderResponse } from "./fixtures/infra-diagrams-mermaid";
import { FND115_FINDING_ID, FND115_RUN_ID } from "./fixtures/fnd115-contradiction-review";
import {
  FND115_ARCHITECTURE_SNAPSHOT_ID,
  fixtureFnd115DiagramMermaidResourceCoverage,
  registerFnd115ArchitectureInfraSnapshotListRoute,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-architecture-infra-mock-routes";

const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;

test("Diagrams workbench surfaces FND-115 contradiction when runId and snapshot coverage align @fnd115-diagrams-workbench", async ({
  page,
}) => {
  test.setTimeout(120_000);

  const baseRender = elevenVnetPeerGridRenderResponse();

  await registerFnd115ArchitectureInfraSnapshotListRoute(page, snapshotId);
  await registerFnd115ContradictionMockRoutes(page);

  await page.route("**/api/proxy/v1/infra-evidence/snapshots**", async (route) => {
    const url = route.request().url();

    if (url.includes("/operator-inferred-connections")) {
      await route.fulfill({ json: [] });
      return;
    }

    if (url.includes("/mermaid/preview")) {
      await route.fulfill({
        json: {
          snapshotId,
          modes: [{ mode: "executive", status: "Succeeded", nodeCount: 1, edgeCount: 0, mermaid: null, fallbackArtifacts: [] }],
        },
      });
      return;
    }

    if (url.includes("/mermaid")) {
      await route.fulfill({
        json: {
          ...baseRender,
          snapshotId,
          status: "Succeeded",
          resourceCoverage: fixtureFnd115DiagramMermaidResourceCoverage(snapshotId),
        },
      });
      return;
    }

    await route.fulfill({
      json: {
        items: [{
          snapshotId,
          subscriptionName: "sub",
          subscriptionId: "/subscriptions/sub",
          capturedUtc: "2026-01-01T00:00:00Z",
          resourceCount: 1,
        }],
        totalCount: 1,
        page: 1,
        pageSize: 50,
        hasMore: false,
      },
    });
  });

  await page.goto(
    `/governance/infrastructure/diagrams?snapshotId=${snapshotId}&runId=${FND115_RUN_ID}&subscriptionId=%2Fsubscriptions%2Fsub`,
    { waitUntil: "domcontentloaded" },
  );

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();

  const link = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(link).toBeVisible({ timeout: 30_000 });
  const impactsHref = await link.getAttribute("href");
  expect(impactsHref).toContain("/governance/infrastructure/engineering-coverage-impacts");
  expect(impactsHref).toContain(`runId=${FND115_RUN_ID}`);
  expect(impactsHref).toContain(`snapshotId=${snapshotId}`);
  expect(impactsHref).toContain(`findingId=${FND115_FINDING_ID}`);
});