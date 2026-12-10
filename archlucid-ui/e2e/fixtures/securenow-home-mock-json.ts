import { SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID } from "./securenow-fixture-path-inspect";

const MOCK_HOME_SNAPSHOT_ID = SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID;

function freshCaptureUtc(): string {
  return new Date().toISOString();
}

export function getSecureNowHomeInfraEvidenceSnapshotsMockJson(): unknown {
  return {
    items: [
      {
        snapshotId: MOCK_HOME_SNAPSHOT_ID,
        subscriptionName: "mock-subscription",
        subscriptionId: "/subscriptions/mock-sub",
        capturedUtc: freshCaptureUtc(),
        resourceCount: 3,
        captureStatus: "Succeeded",
      },
    ],
    totalCount: 1,
    page: 1,
    pageSize: 20,
    hasMore: false,
  };
}

export function getSecureNowHomeInfraEvidenceDiffsMockJson(): unknown {
  return [
    {
      diffId: "mock-diff-01",
      totalChanges: 2,
    },
  ];
}

export function getSecureNowHomeRemediationFactorySummaryMockJson(): unknown {
  return {
    factoryMetrics: {
      openFindings: 1,
      criticalExposureCount: 0,
      remediatedThisWeek: 0,
      verificationFailureCount: 0,
      businessBlockedCount: 0,
    },
    openInstancesByStatus: {
      ChangeImplemented: 0,
      VerificationFailed: 0,
    },
    waves: [],
  };
}

export function getSecureNowHomeAssignedToMeCountMockJson(): unknown {
  return { count: 0 };
}

export function getSecureNowHomeRankedPathsMockJson(): unknown {
  return {
    succeeded: true,
    items: [],
    topCutPoints: [],
    totalCount: 0,
    page: 1,
    pageSize: 1,
    hasMore: false,
  };
}