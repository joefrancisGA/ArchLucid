import { renderDiagramsWorkbenchTest as render } from "@/testing/render-diagrams-workbench-test";
import { fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RESOURCE_HUB_RUN_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-diagrams-filter-url";

import { DiagramsWorkbenchClient } from "./DiagramsWorkbenchClient";

const {
  reportProps,
  fetchInfraEvidenceSnapshotsMock,
  fetchInfraEvidenceMermaidRenderMock,
  fetchInfraEvidenceMermaidPreviewMock,
} = vi.hoisted(() => ({
  reportProps: vi.fn(),
  fetchInfraEvidenceSnapshotsMock: vi.fn(),
  fetchInfraEvidenceMermaidRenderMock: vi.fn(),
  fetchInfraEvidenceMermaidPreviewMock: vi.fn(),
}));

let searchParams = new URLSearchParams();
const pathname = "/governance/infrastructure/diagrams";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => pathname,
  useSearchParams: () => searchParams,
}));

vi.mock("@/hooks/use-tenant-branding-presentation-query", () => ({
  useTenantBrandingPresentationQuery: () => ({ data: null }),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" }),
}));

vi.mock("@/lib/use-iana-time-zone-preference", () => ({
  useIanaTimeZonePreference: () => ({
    ianaTimeZoneId: "America/New_York",
    mounted: true,
    accountSyncState: "idle",
    setAndPersist: vi.fn(),
  }),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: fetchInfraEvidenceSnapshotsMock,
  formatInfraEvidenceApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-mermaid-api", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/infra-evidence/infra-evidence-mermaid-api")>();
  return {
    ...actual,
    fetchInfraEvidenceMermaidRender: fetchInfraEvidenceMermaidRenderMock,
    fetchInfraEvidenceMermaidPreview: fetchInfraEvidenceMermaidPreviewMock,
    downloadInfraEvidenceMermaidPng: vi.fn(),
    formatInfraEvidenceMermaidApiError: (error: unknown) => String(error),
  };
});

vi.mock("@/components/architecture/ArchitectureDiagramViewer", () => ({
  ArchitectureDiagramViewer: () => <div data-testid="architecture-diagram-viewer-mock" />,
}));

vi.mock("@/components/infra-evidence/SecureNowQuestionQueue", () => ({
  SecureNowQuestionQueue: () => null,
  SecureNowQuestionQueueProvider: ({ children }: { children: React.ReactNode }) => children,
  SecureNowQuestionQueueSnapshotPromo: () => null,
  SecureNowQuestionQueueBar: () => null,
  useSecureNowQuestionQueue: () => ({ drawerOpen: false, currentQuestion: null }),
  useSecureNowQuestionSubjectNodeId: () => null,
}));

vi.mock("@/lib/use-nav-surface", () => ({
  useNavSurface: () => ({
    layerGuidance: { layerBadge: "Advanced", headline: "Diagrams", useWhen: "Render", firstPilotNote: null },
    contextHints: { layerHeaderEnterpriseRankCue: null },
  }),
}));

vi.mock("@/lib/security-evidence-path-api", () => ({
  fetchSecurityEvidencePathDetail: vi.fn(),
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
    readonly coverage: { evidenceArtifactId?: string } | null;
  }) => {
    reportProps(props);
    return <div data-testid="diagrams-workbench-fnd115-contradiction-stub" />;
  },
}));

const snapshotId = "11111111-1111-1111-1111-111111111111";
const runId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

const resourceCoverage = {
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

describe("DiagramsWorkbenchClient FND-115 snapshot pin", () => {
  beforeEach(() => {
    reportProps.mockReset();
    fetchInfraEvidenceSnapshotsMock.mockReset();
    fetchInfraEvidenceMermaidRenderMock.mockReset();
    fetchInfraEvidenceMermaidPreviewMock.mockReset();
    window.sessionStorage.clear();

    searchParams = new URLSearchParams();
    searchParams.set(INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM, snapshotId);
    searchParams.set(RESOURCE_HUB_RUN_ID_PARAM, runId);
    searchParams.set("subscriptionId", "/subscriptions/sub");

    fetchInfraEvidenceSnapshotsMock.mockResolvedValue({
      items: [{
        snapshotId,
        subscriptionName: "sub",
        subscriptionId: "/subscriptions/sub",
        subscriptionName: "Prod",
        capturedUtc: "2026-01-01T00:00:00Z",
        captureStatus: 1,
        resourceCount: 1,
      }],
      totalCount: 1,
      page: 1,
      pageSize: 50,
      hasMore: false,
    });

    fetchInfraEvidenceMermaidPreviewMock.mockResolvedValue({
      snapshotId,
      modes: [{
        mode: "executive",
        status: "Succeeded",
        nodeCount: 2,
        edgeCount: 1,
        mermaid: null,
        fallbackArtifacts: [],
      }],
      completenessWarnings: [],
      resourceCoverage,
    });

    fetchInfraEvidenceMermaidRenderMock.mockImplementation(async () => ({
      snapshotId,
      mode: "executive",
      fallbackKey: null,
      status: "Succeeded",
      mermaid: "flowchart LR\n  A-->B",
      metrics: { nodeCount: 2, edgeCount: 1, subgraphCount: 0, maxDegree: 1, crossSubgraphEdgeCount: 0, textSizeBytes: 100, layoutEstimate: 50 },
      fallbackArtifacts: [],
      resourceCoverage,
    }));
  });

  it("forwards url runId and selected snapshotId into the contradiction report", async () => {
    render(<DiagramsWorkbenchClient />);

    const subscriptionPicker = await screen.findByTestId("infra-diagrams-subscription-picker");
    fireEvent.change(subscriptionPicker, { target: { value: "/subscriptions/sub" } });

    await waitFor(() => {
      expect(screen.getByTestId("diagrams-workbench-fnd115-contradiction-stub")).toBeInTheDocument();
    });

    expect(reportProps).toHaveBeenCalled();
    const props = reportProps.mock.calls.at(-1)?.[0] as {
      runId: string;
      snapshotId: string;
      coverage: { evidenceArtifactId?: string } | null;
    };
    expect(props.runId).toBe(runId);
    expect(props.snapshotId).toBe(snapshotId);

    await waitFor(() => {
      const pinned = reportProps.mock.calls
        .map((call) => call[0] as { coverage: { evidenceArtifactId?: string } | null })
        .find((row) => row.coverage?.evidenceArtifactId === snapshotId);
      expect(pinned).toBeDefined();
    });
  });
});