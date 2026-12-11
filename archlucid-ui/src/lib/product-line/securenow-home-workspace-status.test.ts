import { describe, expect, it } from "vitest";

import type { InfraEvidenceSnapshotSummary } from "@/lib/infra-evidence/infra-evidence-drift-types";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import {
  SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
} from "@/lib/governance/governance-route-paths";
import type { SecureNowCollectionMissingInput } from "@/lib/product-line/securenow-collection-missing-reason";
import { resolveSecureNowCollectionMissingDetail } from "@/lib/product-line/securenow-collection-missing-reason";
import {
  resolveSecureNowHomeWorkspaceStatus,
  type SecureNowHomeCount,
  type SecureNowHomeWorkspaceStatusInput,
} from "@/lib/product-line/securenow-home-workspace-status";
import {
  SECURENOW_HOME_COUNT_LOAD_FAILED_REASON,
  SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE,
  SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE,
  SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
  SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
  SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
  SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
  SECURENOW_HOME_PRIMARY_REVIEW_PRIORITY,
  SECURENOW_HOME_PRIMARY_RUN_FIRST_COLLECTION,
  SECURENOW_HOME_PRIMARY_VIEW_ARCHITECTURE,
  SECURENOW_HOME_READ_ONLY_CLAUSE,
  SECURENOW_HOME_SAMPLE_HEADLINE,
  SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION,
} from "@/lib/product-line/securenow-home-workspace-status-copy";

const NOW = new Date("2026-12-05T00:00:00.000Z");

const COMPLETE_SETUP: SecureNowCollectionMissingInput = {
  hasConfiguredProvider: true,
  azureSubscriptionIdsPresent: true,
  hasSuccessfulPull: true,
};

const MISSING_CONNECTION: SecureNowCollectionMissingInput = {
  hasConfiguredProvider: false,
  azureSubscriptionIdsPresent: false,
  hasSuccessfulPull: false,
};

const MISSING_CAPTURE: SecureNowCollectionMissingInput = {
  hasConfiguredProvider: true,
  azureSubscriptionIdsPresent: true,
  hasSuccessfulPull: false,
};

function known(value: number): SecureNowHomeCount {
  return { kind: "known", value };
}

function snapshot(overrides: Partial<InfraEvidenceSnapshotSummary> = {}): InfraEvidenceSnapshotSummary {
  return {
    snapshotId: "snap-1",
    subscriptionId: "sub-1",
    subscriptionName: "Contoso",
    capturedUtc: "2026-12-04T00:00:00.000Z",
    captureStatus: "Succeeded",
    resourceCount: 4,
    relationshipCount: 1,
    ...overrides,
  };
}

function input(overrides: Partial<SecureNowHomeWorkspaceStatusInput> = {}): SecureNowHomeWorkspaceStatusInput {
  return {
    nowUtc: NOW,
    isSampleWorkspace: false,
    workspaceLabel: "Contoso workspace",
    snapshotsState: "ready",
    snapshotsErrorMessage: null,
    snapshots: [snapshot()],
    collectionSetupState: "ready",
    collectionSetup: COMPLETE_SETUP,
    partialCapture: false,
    partialCaptureHref: "/integrations/cloud-connections?securenowReturnPath=%2F",
    assigned: known(0),
    criticalExposure: known(0),
    awaitingVerification: known(0),
    verificationFailed: known(0),
    laterCaptureState: "present",
    firstRankedPathId: null,
    rankedPathsState: "ready",
    ...overrides,
  };
}

describe("resolveSecureNowHomeWorkspaceStatus", () => {
  it("keeps the sample label and opens the sample finding instead of a live headline", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      isSampleWorkspace: true,
      firstRankedPathId: "path-1",
    }));

    expect(status.phase).toBe("sample");
    expect(status.headline).toBe(SECURENOW_HOME_SAMPLE_HEADLINE);
    expect(status.headline).not.toBe(SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE);
    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
      href: `${SECURENOW_REMEDIATION_FACTORY_PATH}?pathId=path-1`,
    });
    expect(status.primaryAction?.label).not.toBe(SECURENOW_HOME_PRIMARY_VIEW_ARCHITECTURE);
    expect(status.readOnlyClause).toBe(SECURENOW_HOME_READ_ONLY_CLAUSE);
  });

  it("names optional Azure setup when no capture exists and no Azure cloud connection is configured", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      snapshots: [],
      collectionSetup: MISSING_CONNECTION,
    }));

    expect(status.headline).toBe(SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE);
    expect(status.detail).toBe(resolveSecureNowCollectionMissingDetail(MISSING_CONNECTION));
    expect(status.detail).toMatch(/Azure cloud connection/i);
    expect(status.detail).toMatch(/optional/i);
    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
      href: "/integrations/cloud-connections#cloud-connections-options-heading",
    });
    expect(status.cards[0]?.diagramLink).toBeNull();
    expect(status.cards[1]?.body).toMatch(/Not assessed/);
    expect(status.cards[1]?.body).not.toMatch(/\b0\b/);
  });

  it("asks for the first collection when the connection exists and capture has not succeeded", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      snapshots: [snapshot({ captureStatus: "Failed" })],
      collectionSetup: MISSING_CAPTURE,
    }));

    expect(status.headline).toBe(SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE);
    expect(status.detail).toBe("Inventory capture failed.");
    expect(status.primaryAction?.label).toBe(SECURENOW_HOME_PRIMARY_RUN_FIRST_COLLECTION);
    expect(status.primaryAction?.label).not.toBe(SECURENOW_HOME_PRIMARY_CONNECT_SOURCE);
  });

  it("points a partial capture at collection status instead of a clean live summary", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      partialCapture: true,
      snapshots: [
        snapshot({ snapshotId: "partial", captureStatus: "Partial", capturedUtc: "2026-12-04T00:00:00.000Z" }),
        snapshot({ snapshotId: "good", captureStatus: "Succeeded", capturedUtc: "2026-12-01T00:00:00.000Z" }),
      ],
    }));

    expect(status.headline).toBe(SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE);
    expect(status.detail).toBe("Inventory capture completed with gaps.");
    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
      href: "/integrations/cloud-connections?securenowReturnPath=%2F",
    });
    expect(status.cards[0]?.diagramLink?.href).toBe(SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH);
    expect(status.cards[0]?.diagramLink?.label).toBe("Diagram for Contoso");
  });

  it("treats a succeeded capture older than the inventory freshness window as out of date", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      snapshots: [snapshot({ capturedUtc: "2026-11-01T00:00:00.000Z" })],
    }));

    expect(status.phase).toBe("collection-incomplete");
    expect(status.headline).toBe(SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE);
    expect(status.detail).toMatch(/may not reflect current estate/);
    expect(status.primaryAction?.label).toBe(SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION);
    expect(status.primaryAction?.href).toBe(CLOUD_CONNECTIONS_PATH);
  });

  it("reviews the assigned finding when live evidence has one", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      assigned: known(2),
      firstRankedPathId: "path-9",
    }));

    expect(status.phase).toBe("live-ready");
    expect(status.headline).toMatch(/Contoso, collected /);
    expect(status.headline).toMatch(/2 assigned to you/);
    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
      href: SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
    });
    expect(status.cards[1]?.body).toBe("2 assigned to you. No critical exposure.");
    expect(status.cards[0]?.link.href).not.toBe(CLOUD_CONNECTIONS_PATH);
  });

  it("does not render a failed count as zero", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      assigned: { kind: "not-assessed", reason: SECURENOW_HOME_COUNT_LOAD_FAILED_REASON },
      firstRankedPathId: "path-2",
    }));

    expect(status.cards[1]?.body).toBe(`Not assessed. ${SECURENOW_HOME_COUNT_LOAD_FAILED_REASON}`);
    expect(status.cards[1]?.body).not.toMatch(/\b0\b/);
    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_REVIEW_PRIORITY,
      href: `${SECURENOW_REMEDIATION_FACTORY_PATH}?pathId=path-2`,
    });
  });

  it("says verification is waiting on a new collection when there is no later capture", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      laterCaptureState: "none",
      awaitingVerification: known(0),
      verificationFailed: known(0),
    }));

    expect(status.cards[2]?.body).toBe(SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION);
    expect(status.cards[2]?.body).not.toMatch(/None waiting/);
  });

  it("keeps known verification work visible while waiting for a later capture", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      laterCaptureState: "none",
      awaitingVerification: known(2),
      verificationFailed: known(0),
    }));

    expect(status.cards[2]?.body).toContain(SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION);
    expect(status.cards[2]?.body).toContain("2 waiting for a check.");
  });

  it("uses architecture only when live evidence has no finding and no verification work", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input());

    expect(status.primaryAction).toEqual({
      label: SECURENOW_HOME_PRIMARY_VIEW_ARCHITECTURE,
      href: SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
    });
  });

  it("opens failed checks when verification failed and nothing is assigned", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      verificationFailed: known(3),
    }));

    expect(status.primaryAction).toEqual({
      label: "Review verification",
      href: `${SECURENOW_REMEDIATION_INSTANCES_PATH}?status=VerificationFailed`,
    });
  });

  it("reports the snapshot error instead of an empty workspace", () => {
    const status = resolveSecureNowHomeWorkspaceStatus(input({
      snapshotsState: "error",
      snapshotsErrorMessage: "Snapshot list unavailable",
      snapshots: [],
    }));

    expect(status.headline).toBe("Not assessed.");
    expect(status.detail).toBe("Snapshot list unavailable");
    expect(status.announceAlert).toBe(true);
    expect(status.cards[1]?.body).toMatch(/Not assessed/);
    expect(status.cards[1]?.body).not.toMatch(/\b0\b/);
  });
});
