import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const flags = vi.hoisted(() => ({
  sample: false,
  partial: false,
}));

const setupState = vi.hoisted(() => ({
  current: {
    collectionInput: {
      hasConfiguredProvider: false,
      azureSubscriptionIdsPresent: false,
      hasSuccessfulPull: false,
    },
    isPending: false,
    isError: false,
  },
}));

const assignedState = vi.hoisted(() => ({
  current: {
    data: 0 as number | null | undefined,
    isPending: false,
    isError: false,
    error: null as Error | null,
  },
}));

const api = vi.hoisted(() => ({
  fetchInfraEvidenceSnapshots: vi.fn(),
  fetchInfraEvidenceDiffsForSnapshot: vi.fn(),
  fetchRemediationFactorySummary: vi.fn(),
  fetchRemediationInstances: vi.fn(),
  fetchRankedSecurityEvidencePaths: vi.fn(),
  fetchSecurityEvidencePathAttackPathReport: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "tenant-1", workspaceId: "ws-1", projectId: "prj-1" }),
}));

vi.mock("@/hooks/use-tenant-workspaces-list-query", () => ({
  useTenantWorkspacesListQuery: () => ({
    data: {
      workspaces: [
        {
          workspaceId: "ws-1",
          name: "Contoso workspace",
          defaultProjectId: "prj-1",
          projects: [{ projectId: "prj-1", name: "Contoso" }],
        },
      ],
    },
    isPending: false,
    isError: false,
  }),
}));

vi.mock("@/hooks/use-assigned-to-me-findings-count-query", () => ({
  useAssignedToMeFindingsCountQuery: () => assignedState.current,
}));

vi.mock("@/hooks/use-securenow-collection-setup-input", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/hooks/use-securenow-collection-setup-input")>();

  return {
    ...actual,
    useSecureNowCollectionSetupInput: () => setupState.current,
  };
});

vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({
  useLatestSnapshotCaptureIsPartial: () => flags.partial,
}));

vi.mock("@/lib/scope-switcher-display", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/scope-switcher-display")>();

  return {
    ...actual,
    isSampleWorkspacePresentationScope: () => flags.sample,
  };
});

vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: api.fetchInfraEvidenceSnapshots,
  fetchInfraEvidenceDiffsForSnapshot: api.fetchInfraEvidenceDiffsForSnapshot,
}));

vi.mock("@/lib/infra-evidence/infra-evidence-remediation-api", () => ({
  fetchRemediationFactorySummary: api.fetchRemediationFactorySummary,
  fetchRemediationInstances: api.fetchRemediationInstances,
}));

vi.mock("@/lib/security-evidence-path-api", () => ({
  fetchRankedSecurityEvidencePaths: api.fetchRankedSecurityEvidencePaths,
  fetchSecurityEvidencePathAttackPathReport: api.fetchSecurityEvidencePathAttackPathReport,
}));

vi.mock("@/lib/infra-evidence/securenow-question-queue-api", () => ({
  listSecureNowQuestions: vi.fn(async () => []),
}));

import { SecureNowHomeWorkspaceStatus } from "@/components/product-line/SecureNowHomeWorkspaceStatus";
import {
  SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE,
  SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
  SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
  SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
  SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
  SECURENOW_HOME_READ_ONLY_CLAUSE,
  SECURENOW_HOME_SAMPLE_HEADLINE,
} from "@/lib/product-line/securenow-home-workspace-status-copy";

function succeededSnapshot() {
  return {
    snapshotId: "snap-1",
    subscriptionId: "sub-1",
    subscriptionName: "Contoso",
    capturedUtc: new Date().toISOString(),
    captureStatus: "Succeeded",
    resourceCount: 2,
    relationshipCount: 1,
  };
}

function factorySummary(verificationFailed = 0) {
  return {
    factoryMetrics: {
      openFindings: 1,
      criticalExposureCount: 0,
      remediatedThisWeek: 0,
      verificationFailureCount: verificationFailed,
      businessBlockedCount: 0,
    },
    openInstancesByStatus: {
      ChangeImplemented: 0,
      VerificationFailed: verificationFailed,
    },
    waves: [],
  };
}

function renderStatus(): void {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  render(
    <QueryClientProvider client={queryClient}>
      <SecureNowHomeWorkspaceStatus />
    </QueryClientProvider>,
  );
}

describe("SecureNowHomeWorkspaceStatus", () => {
  beforeEach(() => {
    flags.sample = false;
    flags.partial = false;
    assignedState.current = { data: 0, isPending: false, isError: false, error: null };
    setupState.current = {
      collectionInput: {
        hasConfiguredProvider: false,
        azureSubscriptionIdsPresent: false,
        hasSuccessfulPull: false,
      },
      isPending: false,
      isError: false,
    };
    api.fetchInfraEvidenceSnapshots.mockResolvedValue({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 20,
      hasMore: false,
    });
    api.fetchInfraEvidenceDiffsForSnapshot.mockResolvedValue([]);
    api.fetchRemediationFactorySummary.mockResolvedValue(factorySummary());
    api.fetchRankedSecurityEvidencePaths.mockResolvedValue({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 1,
      topCutPoints: [],
    });
  });

  it("shows sample evidence and the sample finding action", async () => {
    flags.sample = true;
    api.fetchRankedSecurityEvidencePaths.mockResolvedValue({
      items: [{ pathId: "sample-path" }],
      totalCount: 1,
      page: 1,
      pageSize: 1,
      topCutPoints: [],
    });
    renderStatus();

    expect(await screen.findByTestId("securenow-home-workspace-status-headline")).toHaveTextContent(
      SECURENOW_HOME_SAMPLE_HEADLINE,
    );
    expect(screen.getByTestId("securenow-home-workspace-status-headline")).not.toHaveTextContent(
      SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE,
    );
    expect(await screen.findByTestId("securenow-home-workspace-status-primary")).toHaveTextContent(
      SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
    );
    expect(screen.getByTestId("securenow-home-workspace-status-primary")).toHaveAttribute(
      "href",
      "/security/remediation-factory?pathId=sample-path",
    );
    expect(screen.getByTestId("securenow-home-workspace-status-read-only")).toHaveTextContent(
      SECURENOW_HOME_READ_ONLY_CLAUSE,
    );
  });

  it("offers optional Azure connections when nothing has been collected", async () => {
    renderStatus();

    expect(await screen.findByRole("heading", { name: SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE })).toBeInTheDocument();
    expect(await screen.findByTestId("securenow-home-workspace-status-primary")).toHaveTextContent(
      SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
    );
  });

  it("shows collection status when the latest capture is partial", async () => {
    flags.partial = true;
    api.fetchInfraEvidenceSnapshots.mockResolvedValue({
      items: [
        { ...succeededSnapshot(), snapshotId: "partial", captureStatus: "Partial" },
        succeededSnapshot(),
      ],
      totalCount: 2,
      page: 1,
      pageSize: 20,
      hasMore: false,
    });
    renderStatus();

    expect(
      await screen.findByRole("heading", { name: "Showing evidence from the last successful collection." }),
    ).toBeInTheDocument();
    expect(screen.getByTestId("securenow-home-workspace-status-primary")).toHaveTextContent(
      SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
    );
  });

  it("reviews the assigned finding when the latest capture succeeded", async () => {
    assignedState.current = { data: 4, isPending: false, isError: false, error: null };
    api.fetchInfraEvidenceSnapshots.mockResolvedValue({
      items: [succeededSnapshot()],
      totalCount: 1,
      page: 1,
      pageSize: 20,
      hasMore: false,
    });
    api.fetchInfraEvidenceDiffsForSnapshot.mockResolvedValue([{ diffId: "diff-1", totalChanges: 2 }]);
    renderStatus();

    expect(await screen.findByTestId("securenow-home-workspace-status-primary")).toHaveTextContent(
      SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
    );
    expect(screen.getByTestId("securenow-home-workspace-status-primary")).toHaveAttribute(
      "href",
      "/security/assigned-to-me",
    );
  });

  it("keeps verification and recent changes together without requesting a second verification count", async () => {
    api.fetchInfraEvidenceSnapshots.mockResolvedValue({
      items: [succeededSnapshot(), { ...succeededSnapshot(), snapshotId: "previous" }],
      totalCount: 2,
      page: 1,
      pageSize: 20,
      hasMore: false,
    });
    api.fetchInfraEvidenceDiffsForSnapshot.mockResolvedValue([{ diffId: "diff-1", totalChanges: 1 }]);
    api.fetchRemediationFactorySummary.mockResolvedValue({
      ...factorySummary(1),
      openInstancesByStatus: { ChangeImplemented: 2, VerificationFailed: 1 },
    });
    api.fetchSecurityEvidencePathAttackPathReport.mockImplementation(async (snapshotId: string) => ({
      snapshotId,
      vulnerableAttackPaths: [],
      unevaluatedGroups: [{ pathIds: [snapshotId === "previous" ? "old" : "new"] }],
    }));
    renderStatus();

    const status = within(screen.getByTestId("securenow-home-workspace-status"));
    const verification = within(status.getByTestId("securenow-home-workspace-status-verification"));
    expect(await verification.findByText("2 waiting for a check. 1 check failed.")).toBeInTheDocument();
    expect(verification.getByRole("link", { name: "Checks failed" })).toHaveAttribute(
      "href", "/security/remediation-instances?status=VerificationFailed",
    );
    const resume = within(await status.findByRole("region", { name: "Resume work" }));
    expect(await resume.findByRole("link", { name: "Recent changes" })).toHaveAttribute("href", "/infrastructure/snapshots-drift");
    expect(resume.getByText(/1 path id added and 1 gone/)).toBeInTheDocument();
    expect(resume.queryByRole("link", { name: "Awaiting verification" })).not.toBeInTheDocument();
    expect(api.fetchRemediationInstances).not.toHaveBeenCalled();
  });

  it("says a failed assigned count was not assessed", async () => {
    assignedState.current = {
      data: undefined,
      isPending: false,
      isError: true,
      error: new Error("assigned failed"),
    };
    api.fetchInfraEvidenceSnapshots.mockResolvedValue({
      items: [succeededSnapshot()],
      totalCount: 1,
      page: 1,
      pageSize: 20,
      hasMore: false,
    });
    api.fetchInfraEvidenceDiffsForSnapshot.mockResolvedValue([{ diffId: "diff-1", totalChanges: 1 }]);
    renderStatus();

    const priority = await screen.findByTestId("securenow-home-workspace-status-priority");

    expect(priority).toHaveTextContent(/Not assessed/);
    expect(priority).not.toHaveTextContent(/\b0\b/);
  });
});
