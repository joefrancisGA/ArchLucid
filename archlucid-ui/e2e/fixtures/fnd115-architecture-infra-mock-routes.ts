import type { Page } from "@playwright/test";

import {
  fixtureFnd115PathInspectAttackPathReport,
  registerFnd115ContradictionMockRoutes,
} from "./fnd115-contradiction-review";

export { registerFnd115ContradictionMockRoutes } from "./fnd115-contradiction-review";
import { registerSecureNowFixturePathInspectFnd115ReportRoute } from "./securenow-fixture-path-inspect";

export const FND115_ARCHITECTURE_SNAPSHOT_ID = "11111111-1111-1111-1111-111111111111" as const;

export function fixtureFnd115ArchitectureHubPayload(cloudResourceId: string, snapshotId: string) {
  return {
    cloudResourceId,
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
    operationalSecurityFindings: {
      streamKind: "OperationalSecurity",
      streamLabel: "Operational security",
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 25,
      hasMore: false,
    },
    architectureReviewFindings: {
      streamKind: "ArchitectureReview",
      streamLabel: "Architecture review",
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 25,
      hasMore: false,
    },
    remediationInstances: { items: [], totalCount: 0, page: 1, pageSize: 25, hasMore: false },
    recentChanges: [],
    auditLineageLink: {
      available: false,
      degradedReason: "Fixture hub",
      relativePath: null,
      assessmentId: null,
      auditEvidenceSnapshotId: null,
      controlId: null,
      controlNumber: null,
      controlTitle: null,
      matches: [],
    },
    evidencePointers: [],
  };
}

export async function registerFnd115ArchitectureInfraSnapshotListRoute(
  page: Page,
  snapshotId: string,
): Promise<void> {
  await page.route("**/api/proxy/v1/infra-evidence/snapshots**", async (route) => {
    const url = route.request().url();

    if (url.includes("/operator-inferred-connections") || url.includes("/mermaid")) {
      await route.fallback();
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
}

export async function registerFnd115ArchitectureHubRoutes(
  page: Page,
  options: { readonly cloudResourceId: string; readonly snapshotId: string },
): Promise<void> {
  const hubFixture = fixtureFnd115ArchitectureHubPayload(options.cloudResourceId, options.snapshotId);

  await page.route("**/api/proxy/v1/infra-evidence/cloud-resources**", async (route) => {
    const url = route.request().url();

    if (url.includes(options.cloudResourceId) && url.includes("/hub")) {
      await route.fulfill({ json: hubFixture });
      return;
    }

    await route.fulfill({
      json: {
        items: [{
          cloudResourceId: options.cloudResourceId,
          externalResourceId: hubFixture.externalResourceId,
          displayName: "store",
          resourceType: hubFixture.resourceType,
          resourceGroup: "rg",
          region: "eastus",
          lastSeenUtc: "2026-01-01T00:00:00Z",
          workCounts: {
            openOperationalFindingsCount: 0,
            openRemediationInstancesCount: 0,
            inventoryDriftChangeCount: 0,
          },
        }],
        totalCount: 1,
        page: 1,
        pageSize: 50,
        hasMore: false,
      },
    });
  });

  await registerFnd115ArchitectureInfraSnapshotListRoute(page, options.snapshotId);
  await registerSecureNowFixturePathInspectFnd115ReportRoute(
    page,
    fixtureFnd115PathInspectAttackPathReport(options.snapshotId),
  );
  await registerFnd115ContradictionMockRoutes(page);
}

export function fixtureFnd115DiagramMermaidResourceCoverage(snapshotId: string) {
  return {
    schema: 1,
    state: "incomplete",
    evidenceArtifactId: snapshotId,
    counts: { partial: 1 },
    omittedRows: 0,
    rows: [
      {
        resourceId: "res-storage",
        resourceName: "storage",
        resourceType: "Microsoft.Storage/storageAccounts",
        dimension: "AllowBlobPublicAccess",
        state: "inconclusive",
        reason: "unresolved_evidence_conflict",
        findingCount: null,
        engine: null,
        engineRevision: null,
      },
    ],
  };
}