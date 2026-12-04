import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

let searchParams = new URLSearchParams("");

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/security/remediation-instances",
  useSearchParams: () => searchParams,
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" }),
}));

vi.mock("@/hooks/use-infra-evidence-resource-hub-audit-lineage", () => ({
  useInfraEvidenceResourceHubAuditLineage: () => ({ hub: null, loading: false, loadError: null }),
}));

vi.mock("@/hooks/use-operator-relative-freshness-now-ms", () => ({
  useOperatorRelativeFreshnessNowMs: () => Date.now(),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: vi.fn(async () => ({
    items: [
      {
        snapshotId: "11111111-1111-1111-1111-111111111111",
        subscriptionId: "sub-1",
        subscriptionName: "Prod",
        capturedUtc: "2026-09-01T12:00:00Z",
        captureStatus: 1,
        resourceCount: 12,
        relationshipCount: 4,
      },
    ],
    totalCount: 1,
    page: 1,
    pageSize: 20,
    hasMore: false,
  })),
  formatInfraEvidenceApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-remediation-api", () => ({
  fetchRemediationInstances: vi.fn(async () => [
    {
      instanceId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      findingId: "22222222-2222-2222-2222-222222222222",
      patternKey: "storage.encrypt-at-rest",
      status: "PreflightBlocked",
      automationLevel: "Guided",
      cloudResourceId: "33333333-3333-3333-3333-333333333333",
      waveId: null,
      createdUtc: "2026-09-01T12:00:00Z",
      updatedUtc: "2026-09-01T12:00:00Z",
    },
  ]),
  fetchRemediationFactorySummary: vi.fn(async () => ({
    factoryMetrics: {
      openFindings: 4,
      remediatedThisWeek: 1,
      verificationFailureCount: 0,
      businessBlockedCount: 1,
    },
    openInstancesByStatus: { PreflightBlocked: 1 },
    waves: [{ waveId: "wave-1", name: "Wave A", status: "Active", memberCount: 2, targetSize: 5 }],
  })),
  fetchRemediationPrioritizedFindings: vi.fn(async () => []),
  fetchRemediationWaves: vi.fn(async () => [{ waveId: "wave-1", name: "Wave A" }]),
  fetchRemediationInstanceDetail: vi.fn(async () => ({
    instance: {
      instanceId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      findingId: "22222222-2222-2222-2222-222222222222",
      patternKey: "storage.encrypt-at-rest",
      status: "PreflightBlocked",
      automationLevel: "Guided",
      cloudResourceId: "33333333-3333-3333-3333-333333333333",
      waveId: null,
      createdUtc: "2026-09-01T12:00:00Z",
      updatedUtc: "2026-09-01T12:00:00Z",
    },
    finding: null,
    activeMatch: null,
    evidence: [],
    verifiedRemediationAssociations: [],
  })),
  matchOperationalFinding: vi.fn(),
  createRemediationInstance: vi.fn(),
  runRemediationPreflight: vi.fn(),
  approveRemediationInstance: vi.fn(),
  assignRemediationWave: vi.fn(),
  executeRemediationInstance: vi.fn(),
  verifyRemediationInstance: vi.fn(),
  closeRemediationInstance: vi.fn(),
  formatInfraEvidenceRemediationApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/use-nav-surface", () => ({
  useNavSurface: () => ({
    layerGuidance: {
      layerBadge: "Advanced operations",
      headline: "Remediation factory",
      useWhen: "Track instances",
      firstPilotNote: null,
    },
    contextHints: { layerHeaderEnterpriseRankCue: null },
  }),
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
});

import { fetchRemediationInstanceDetail } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import type { RemediationInstanceDetail } from "@/lib/infra-evidence/infra-evidence-remediation-types";
import { RemediationWorkbenchClient } from "./RemediationWorkbenchClient";

const defaultRemediationInstanceDetail: RemediationInstanceDetail = {
  instance: {
    instanceId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
    findingId: "22222222-2222-2222-2222-222222222222",
    patternKey: "storage.encrypt-at-rest",
    status: "PreflightBlocked",
    automationLevel: "Guided",
    cloudResourceId: "33333333-3333-3333-3333-333333333333",
    waveId: null,
    createdUtc: "2026-09-01T12:00:00Z",
    updatedUtc: "2026-09-01T12:00:00Z",
  },
  finding: null,
  activeMatch: null,
  evidence: [],
  verifiedRemediationAssociations: [],
};

describe("RemediationWorkbenchClient SecureNow /security/remediation-instances", () => {
  beforeEach(() => {
    vi.mocked(fetchRemediationInstanceDetail).mockReset();
    vi.mocked(fetchRemediationInstanceDetail).mockResolvedValue(defaultRemediationInstanceDetail);
  });

  it.each(["response", "error"])("ignores a late detail %s for the previous instance", async (outcome) => {
    const currentInstanceId = "bbbbbbbb-cccc-dddd-eeee-ffffffffffff";
    const olderDetail = {
      ...defaultRemediationInstanceDetail,
      instance: { ...defaultRemediationInstanceDetail.instance, patternKey: "older.pattern" },
    };
    const currentDetail = {
      ...defaultRemediationInstanceDetail,
      instance: { ...defaultRemediationInstanceDetail.instance, instanceId: currentInstanceId, patternKey: "current.pattern" },
    };
    let completeOldRequest = () => {
      throw new Error("Expected the first instance request to start.");
    };
    vi.mocked(fetchRemediationInstanceDetail)
      .mockImplementationOnce(() => new Promise((resolve, reject) => {
        completeOldRequest = () => {
          if (outcome === "error") {
            reject(new Error("Previous detail failed."));
          } else {
            resolve(olderDetail);
          }
        };
      }))
      .mockResolvedValue(currentDetail);

    searchParams = new URLSearchParams({ instanceId: olderDetail.instance.instanceId });
    const { rerender } = render(<RemediationWorkbenchClient />);
    expect(fetchRemediationInstanceDetail).toHaveBeenCalledWith(olderDetail.instance.instanceId);

    searchParams = new URLSearchParams({ instanceId: currentInstanceId });
    rerender(<RemediationWorkbenchClient />);
    expect(await screen.findByRole("heading", { name: "current.pattern" })).toBeInTheDocument();

    await act(async () => {
      completeOldRequest();
    });

    expect(screen.queryByRole("heading", { name: "current.pattern" })).toBeInTheDocument();
    expect(screen.queryByTestId("infra-remediation-load-error-panel")).toBeNull();
  });

  it("renders context strip, refresh control, and blocked lifecycle reasons", async () => {
    searchParams = new URLSearchParams("");
    render(<RemediationWorkbenchClient />);

    expect(await screen.findByTestId("remediation-workbench-context-strip")).toBeInTheDocument();
    expect(screen.getByTestId("infra-remediation-refresh-button")).toBeInTheDocument();
    expect(screen.getByTestId("infra-remediation-scope-status")).toBeInTheDocument();
    expect(screen.getByTestId("infra-remediation-page-shortcuts")).toBeInTheDocument();
    expect(screen.getByTestId("remediation-workbench-context-freshness")).toBeInTheDocument();

    await waitFor(() => {
      expect(screen.getByTestId("infra-remediation-board")).toBeInTheDocument();
    });

    fireEvent.click(await screen.findByTestId("infra-remediation-card-aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

    expect(await screen.findByTestId("infra-remediation-preflight-blocked-reason")).toHaveTextContent(/preflight/i);
    expect(screen.getByTestId("infra-remediation-create-blocked-reason")).toHaveTextContent(/finding id/i);
  });

  it("applies the verification-failed status deep link", async () => {
    searchParams = new URLSearchParams("status=VerificationFailed");
    render(<RemediationWorkbenchClient />);

    expect(await screen.findByTestId("infra-remediation-status-filter")).toHaveTextContent("Verification failed");
    expect(screen.queryByTestId("infra-remediation-card-aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")).not.toBeInTheDocument();
  });

  it("shows framework control and verification snapshot when verified associations are present", async () => {
    const verificationSnapshotId = "44444444-4444-4444-4444-444444444444";
    const controlId = "SC-28";

    vi.mocked(fetchRemediationInstanceDetail).mockResolvedValue({
      ...defaultRemediationInstanceDetail,
      verifiedRemediationAssociations: [
        {
          associationId: "assoc-1",
          instanceId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
          verificationSnapshotId,
          controlId,
          assessmentId: "55555555-5555-5555-5555-555555555555",
          createdUtc: "2026-09-01T12:00:00Z",
          updatedUtc: "2026-09-01T12:00:00Z",
        },
      ],
    });

    searchParams = new URLSearchParams("");
    render(<RemediationWorkbenchClient />);

    await waitFor(() => {
      expect(screen.getByTestId("infra-remediation-board")).toBeInTheDocument();
    });

    fireEvent.click(await screen.findByTestId("infra-remediation-card-aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

    expect(await screen.findByTestId("infra-remediation-verified-associations")).toBeInTheDocument();
    expect(screen.getByTestId("infra-remediation-association-audit-evidence")).toHaveTextContent(controlId);
    expect(screen.getByTestId("infra-remediation-association-verification-snapshot")).toHaveTextContent(
      verificationSnapshotId,
    );
    expect(screen.getByText(/does not verify a newer deployment/i)).toBeInTheDocument();
    expect(screen.getByText(/does not cover the selected inventory snapshot/i)).toBeInTheDocument();
  });

  it.each([
    ["current", "Verification matches the latest captured deployment."],
    ["stale", "Verification is stale for the latest captured deployment."],
    ["unknown", "The deployment observed after verification is unknown."],
  ] as const)("shows %s only as captured deployment proof", async (state, copy) => {
    const verified = "a".repeat(64);
    vi.mocked(fetchRemediationInstanceDetail).mockResolvedValue({
      ...defaultRemediationInstanceDetail,
      deploymentProof: {
        state, verifiedArtifactSha256: verified,
        observedArtifactSha256: state === "unknown" ? null : state === "current" ? verified : "b".repeat(64),
        observedUtc: state === "unknown" ? null : "2026-12-01T00:00:00Z",
      },
    });
    searchParams = new URLSearchParams({ instanceId: defaultRemediationInstanceDetail.instance.instanceId });
    render(<RemediationWorkbenchClient />);
    expect(await screen.findByText(copy)).toBeInTheDocument();
    expect(screen.getByText(`Verified artifact ${verified}`)).toBeInTheDocument();
  });

  it("keeps the recommendation visible when the mounted instance reports expired rollback evidence", async () => {
    vi.mocked(fetchRemediationInstanceDetail).mockResolvedValue({
      ...defaultRemediationInstanceDetail,
      timingAdvisory: {
        recommendation: "Review the proposed change in the approved window.",
        window: "Open",
        rollback: "Expired",
        timingAndRollbackReady: false,
      },
    });

    searchParams = new URLSearchParams("");
    render(<RemediationWorkbenchClient />);
    await screen.findByTestId("infra-remediation-board");
    fireEvent.click(await screen.findByTestId("infra-remediation-card-aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

    const advisory = await screen.findByTestId("infra-remediation-timing-advisory");
    expect(advisory).toHaveTextContent("Review the proposed change in the approved window.");
    expect(advisory).toHaveTextContent("Rollback rehearsal evidence expired.");
    expect(advisory).not.toHaveTextContent("were ready for review");
  });

  it("does not show verified associations when the detail list is empty", async () => {
    searchParams = new URLSearchParams("");
    render(<RemediationWorkbenchClient />);

    await waitFor(() => {
      expect(screen.getByTestId("infra-remediation-board")).toBeInTheDocument();
    });

    fireEvent.click(await screen.findByTestId("infra-remediation-card-aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

    expect(await screen.findByTestId("infra-remediation-preflight-blocked-reason")).toBeInTheDocument();
    expect(screen.queryByTestId("infra-remediation-verified-associations")).not.toBeInTheDocument();
  });
});
