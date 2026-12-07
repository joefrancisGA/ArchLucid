/**
 * Architecture product-line mock: resource hub mounts FND-115 contradiction review + engineering case when runId and snapshotId align.
 */
import { expect, test } from "@playwright/test";

import {
  FND115_HUB_CLOUD_RESOURCE_ID,
  FND115_RUN_ID,
  fixtureFnd115PathInspectAttackPathReport,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";
import {
  registerSecureNowFixturePathInspectFnd115ReportRoute,
  SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
} from "./fixtures/securenow-fixture-path-inspect";

const snapshotId = SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID;

const hubFixture = {
  cloudResourceId: FND115_HUB_CLOUD_RESOURCE_ID,
  externalResourceId:
    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/store",
  resourceType: "Microsoft.Storage/storageAccounts",
  terraformAddress: "azurerm_storage_account.store",
  terraformGenerationMethod: "advisory",
  diagramCorrespondence: null,
  currentConfiguration: {
    snapshotId,
    azureResourceId:
      "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/store",
    resourceType: "Microsoft.Storage/storageAccounts",
    resourceGroup: "rg",
    region: "eastus",
    properties: {},
    tags: {},
  },
  operationalSecurityFindings: { streamKind: "OperationalSecurity", streamLabel: "Operational security", items: [], totalCount: 0, page: 1, pageSize: 25, hasMore: false },
  architectureReviewFindings: { streamKind: "ArchitectureReview", streamLabel: "Architecture review", items: [], totalCount: 0, page: 1, pageSize: 25, hasMore: false },
  remediationInstances: { items: [], totalCount: 0, page: 1, pageSize: 25, hasMore: false },
  recentChanges: [],
  auditLineageLink: { available: false, degradedReason: "Fixture hub", relativePath: null, assessmentId: null, auditEvidenceSnapshotId: null, controlId: null, controlNumber: null, controlTitle: null, matches: [] },
  evidencePointers: [],
};

test("Resource hub diagram tab surfaces FND-115 contradiction and engineering case @fnd115-architecture-hub", async ({
  page,
}) => {
  test.setTimeout(120_000);

  await page.route("**/api/proxy/v1/infra-evidence/cloud-resources**", async (route) => {
    const url = route.request().url();

    if (url.includes(FND115_HUB_CLOUD_RESOURCE_ID) && url.includes("/hub")) {
      await route.fulfill({ json: { ...hubFixture, cloudResourceId: FND115_HUB_CLOUD_RESOURCE_ID } });
      return;
    }

    await route.fulfill({
      json: {
        items: [{
          cloudResourceId: FND115_HUB_CLOUD_RESOURCE_ID,
          externalResourceId: hubFixture.externalResourceId,
          displayName: "store",
          resourceType: hubFixture.resourceType,
          resourceGroup: "rg",
          region: "eastus",
          lastSeenUtc: "2026-01-01T00:00:00Z",
          workCounts: { openOperationalFindingsCount: 0, openRemediationInstancesCount: 0, inventoryDriftChangeCount: 0 },
        }],
        totalCount: 1,
        page: 1,
        pageSize: 50,
        hasMore: false,
      },
    });
  });

  await page.route("**/api/proxy/v1/infra-evidence/snapshots**", async (route) => {
    await route.fulfill({
      json: {
        items: [{ snapshotId, subscriptionName: "sub", capturedUtc: "2026-01-01T00:00:00Z", resourceCount: 1 }],
        totalCount: 1,
        page: 1,
        pageSize: 50,
        hasMore: false,
      },
    });
  });

  await registerSecureNowFixturePathInspectFnd115ReportRoute(page, fixtureFnd115PathInspectAttackPathReport(snapshotId));
  await registerFnd115ContradictionMockRoutes(page);

  const href =
    `/governance/infrastructure/resources/${FND115_HUB_CLOUD_RESOURCE_ID}?tab=diagram&runId=${FND115_RUN_ID}&snapshotId=${snapshotId}`;

  await page.goto(href, { waitUntil: "domcontentloaded" });

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();

  await expect(page.getByRole("link", { name: "Open engineering case impacts" })).toBeVisible({ timeout: 30_000 });
});