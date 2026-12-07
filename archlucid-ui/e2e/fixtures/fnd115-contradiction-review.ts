import type { Page } from "@playwright/test";

import { FIXTURE_PROJECT_ID } from "./ids";
import { fixtureRunDetail } from "./run-detail";
import {
  SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
} from "./securenow-fixture-path-inspect";

export const FND115_RUN_ID = "f0011500-0000-4000-8000-000000000001";
/** Dedicated pre-finalize architecture run for create-home mock E2E (SSR + workbench FND-115 runs stay separate). */
export const FND115_CREATE_HOME_RUN_ID = "f0011500-0000-4000-8000-000000000003" as const;
export const FND115_HUB_CLOUD_RESOURCE_ID = "33333333-3333-3333-3333-333333333333";
export const FND115_FINDING_ID = "fnd115-storage-contradiction";
export const FND115_CASE_ID = "f0011500-0000-4000-8000-000000000002";
export const FND115_IMPACTS_PATH = `/v1/internal/engineering/coverage-gaps/${FND115_CASE_ID}/impacts`;

/** Matches `FND115_ARCHITECTURE_SNAPSHOT_ID` in architecture-infra fixtures (create-home graph pin). */
export const FND115_CREATE_HOME_GRAPH_SNAPSHOT_ID = "11111111-1111-1111-1111-111111111111" as const;

export function fixtureFnd115ContradictionRun() {
  const detail = fixtureRunDetail();
  return {
    ...detail,
    run: {
      ...detail.run,
      runId: FND115_RUN_ID,
      scopeProjectId: FIXTURE_PROJECT_ID,
      description: "FND-115 evidence review",
    },
    analysisCoverage: {
      ...detail.analysisCoverage,
      reasonCodes: ["unresolved_evidence_conflict"],
    },
    findingsSnapshot: {
      checklistCoverage: [{
        findingId: FND115_FINDING_ID,
        findingType: "EvidenceContradiction",
        policyRuleId: "unresolved-evidence-contradiction",
        rationale: "Two scoped receipts disagree about Azure Storage exposure.",
        properties: {
          "evidenceContradiction.review.v1": JSON.stringify({
            schemaVersion: 1,
            observations: [
              { value: "true", source: "inventory-capture", evidenceReference: "inventory-receipt-a", provenance: "ObservedFact" },
              { value: "false", source: "control-plane-read", evidenceReference: "control-plane-receipt-b", provenance: "ObservedFact" },
            ],
            nextStep: "Ask an authorized reviewer to compare both scoped receipts.",
          }),
        },
      }],
    },
  };
}

/** Pre-finalize architecture run with graph snapshot + scoped contradiction (create-home chrome). */
export function fixtureFnd115ContradictionCreateHomeRunDetail() {
  const detail = fixtureFnd115ContradictionRun();

  return {
    ...detail,
    run: {
      ...detail.run,
      runId: FND115_CREATE_HOME_RUN_ID,
      goldenManifestId: undefined,
      graphSnapshotId: FND115_CREATE_HOME_GRAPH_SNAPSHOT_ID,
    },
    goldenManifest: undefined,
    artifactBundle: undefined,
    authorityLifecyclePhase: "Complete",
  };
}

/** Attack-path report payload Path inspect uses before hydrating FND-115 contradiction rows. */
export function fixtureFnd115PathInspectAttackPathReport(snapshotId = SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID) {
  return {
    succeeded: true,
    snapshotId,
    vulnerableAttackPaths: [],
    unevaluatedGroups: [],
    analysisCoverage: {
      state: "incomplete",
      reasonCodes: ["unresolved_evidence_conflict"],
      resourceCoverage: {
        schema: 1,
        state: "incomplete",
        evidenceArtifactId: snapshotId,
        counts: {},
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
      },
    },
  };
}

/** Engineering-case-link + impacts API stubs for create-home (does not override run detail). */
export async function registerFnd115CreateHomeEngineeringRoutes(
  page: Page,
  runId: string = FND115_CREATE_HOME_RUN_ID,
): Promise<void> {
  const engineeringCaseEndpoint =
    `/api/proxy/v1/runs/${runId}/findings/${FND115_FINDING_ID}/evidence-contradiction/engineering-case-link`;

  await page.route(`**${engineeringCaseEndpoint}**`, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        reviewCaseId: FND115_CASE_ID,
        engineeringImpactsPath: FND115_IMPACTS_PATH,
      },
    });
  });

  await page.route(`**${FND115_IMPACTS_PATH}**`, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        caseId: FND115_CASE_ID,
        impactsHref: `/governance/infrastructure/engineering?caseId=${FND115_CASE_ID}`,
      },
    });
  });
}

export async function registerFnd115ContradictionMockRoutes(page: Page): Promise<void> {
  const runDetail = fixtureFnd115ContradictionRun();

  await page.route(`**/api/proxy/v1/runs/${FND115_RUN_ID}**`, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: runDetail });
  });

  await page.route(
    `**/api/proxy/v1/runs/${FND115_RUN_ID}/findings/${FND115_FINDING_ID}/evidence-contradiction/engineering-case-link**`,
    async (route) => {
      if (route.request().method() !== "GET") {
        await route.fallback();
        return;
      }

      await route.fulfill({
        json: {
          reviewCaseId: FND115_CASE_ID,
          engineeringImpactsPath: FND115_IMPACTS_PATH,
        },
      });
    },
  );

  await page.route(`**${FND115_IMPACTS_PATH}**`, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        caseId: FND115_CASE_ID,
        impactsHref: `/governance/infrastructure/engineering?caseId=${FND115_CASE_ID}`,
      },
    });
  });
}
