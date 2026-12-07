import type { Page } from "@playwright/test";

import {
  SECURENOW_SAMPLE_FIXTURE_CUT_POINT,
  SECURENOW_SAMPLE_FIXTURE_HOPS,
  SECURENOW_SAMPLE_FIXTURE_PATH_ID,
} from "@/lib/marketing/securenow-sample-copy";

export const SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID = SECURENOW_SAMPLE_FIXTURE_PATH_ID;

export const SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID =
  "11111111-1111-1111-1111-111111111111" as const;

const PROXY_PATHS_BASE = "/api/proxy/v1/operational-security/paths";
const RANKED_PATH = `${PROXY_PATHS_BASE}/ranked`;
const PATH_DETAIL_PATH = `${PROXY_PATHS_BASE}/${SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID}`;
const PATH_RANK_PATH = `${PATH_DETAIL_PATH}/rank`;

function fixturePathHops() {
  return SECURENOW_SAMPLE_FIXTURE_HOPS.map((hop) => ({
    hopOrdinal: hop.hopOrdinal,
    fromNodeLabel: hop.hopOrdinal === 1 ? "subscription-scope" : "reader-role",
    toNodeLabel: hop.label,
    edgeType: "RoleAssignment",
    provenanceKind: "ObservedFact",
    hopConfidenceBand: "Possible",
    evidenceReference: `fixture-hop-${hop.hopOrdinal}`,
    cloudResourceId: hop.hopOrdinal === 2 ? "33333333-3333-3333-3333-333333333333" : null,
  }));
}

function fixtureRelatedCutPoint() {
  return {
    cutPointId: "cut-fixture-01",
    cutKind: "RoleRemoval",
    cutOrder: 1,
    fromNodeLabel: "storage-account",
    toNodeLabel: hopLabel(2),
    edgeType: "RoleAssignment",
    explanationSummary: SECURENOW_SAMPLE_FIXTURE_CUT_POINT,
    suggestedPatternKey: null,
    operationalCostClass: "Low",
    pathsCollapsedCount: 1,
    leverageScore: 1.5,
    collapsedPathIds: [SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID],
  };
}

function hopLabel(ordinal: number): string {
  const hop = SECURENOW_SAMPLE_FIXTURE_HOPS.find((row) => row.hopOrdinal === ordinal);
  return hop?.label ?? "Hop destination was not stored.";
}

function fixtureRankCore() {
  return {
    pathId: SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID,
    snapshotId: SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
    rankOrder: 1,
    ruleVersion: "SA-09-fixture-v1",
    technicalExposureScore: 0.7,
    privilegeDepthScore: 0.6,
    blastRadiusScore: 0.2,
    businessConsequenceScore: null,
    confidenceBandScore: 0.5,
    compositeSortScore: 0.65,
    explanationSummary: "Fixture ranked path for mock Path inspect.",
    pathKind: "PrivilegePath",
    pathConfidenceBand: "Possible",
    computedUtc: "2026-01-01T00:00:00Z",
    relatedCutPoints: [fixtureRelatedCutPoint()],
  };
}

export function fixtureSecureNowFixturePathRankedPage() {
  const item = fixtureRankCore();
  return {
    items: [item],
    totalCount: 1,
    page: 1,
    pageSize: 25,
    topCutPoints: item.relatedCutPoints,
  };
}

export function fixtureSecureNowFixturePathDetail() {
  return {
    pathId: SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID,
    snapshotId: SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
    pathKind: "PrivilegePath",
    pathConfidenceBand: "Possible",
    weakestHopOrdinal: 2,
    weakestHopReason: "Contributor on storage exceeds Reader-only scope.",
    hops: fixturePathHops(),
    weakestHop: {
      hopOrdinal: 2,
      edgeType: "RoleAssignment",
      hopConfidenceBand: "Possible",
      provenanceKind: "ObservedFact",
      reason: "Contributor on storage exceeds Reader-only scope.",
    },
    explanationTemplate: {
      architectSentence: "Possible path from Reader on the subscription to Contributor on a storage account.",
    },
    relatedCutPoints: [fixtureRelatedCutPoint()],
    routing: [],
  };
}

export function fixtureSecureNowFixturePathRank() {
  return {
    ...fixtureRankCore(),
    breakdownJson: "{}",
    dimensionProse: {
      technicalExposure: "Fixture exposure prose.",
      privilegeDepth: "Fixture privilege prose.",
      blastRadius: "Fixture blast-radius prose.",
      businessConsequence: "Fixture business prose.",
      confidenceBand: "Fixture confidence prose.",
      overall: "Fixture overall rank prose.",
    },
    nextStoredPathRankContext: "Next stored path rank context was not stored.",
  };
}

export async function registerSecureNowFixturePathInspectRoutes(page: Page): Promise<void> {
  await page.route((url) => url.pathname === RANKED_PATH, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureSecureNowFixturePathRankedPage() });
  });

  await page.route((url) => url.pathname === PATH_RANK_PATH, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureSecureNowFixturePathRank() });
  });

  await page.route((url) => url.pathname === PATH_DETAIL_PATH, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureSecureNowFixturePathDetail() });
  });

  await page.route((url) => url.pathname.startsWith(`${PROXY_PATHS_BASE}/report`), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        succeeded: false,
        snapshotId: SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
      },
    });
  });

  await page.route("**/api/proxy/v1/operational-security/remediation-metrics**", async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        openFindings: 0,
        criticalExposureCount: 0,
        remediatedThisWeek: 0,
        verificationFailureCount: 0,
        businessBlockedCount: 0,
      },
    });
  });

  await page.route("**/api/proxy/v1/operational-security/remediation-prioritization/ranked**", async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: [] });
  });

  await page.route(`**${PATH_DETAIL_PATH}/pilot-disposition**`, async (route) => {
    if (route.request().method() === "GET") {
      await route.fulfill({ json: { disposition: null } });
      return;
    }

    await route.fallback();
  });
}

/** Register after {@link registerSecureNowFixturePathInspectRoutes} so the report handler wins. */
export async function registerSecureNowFixturePathInspectFnd115ReportRoute(
  page: Page,
  reportBody: Record<string, unknown>,
): Promise<void> {
  await page.route((url) => url.pathname.startsWith(`${PROXY_PATHS_BASE}/report`), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: reportBody });
  });
}