import { renderDiagramsWorkbenchTest as render } from "@/testing/render-diagrams-workbench-test";
import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

let searchParams = new URLSearchParams();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/governance/infrastructure/diagrams",
  useSearchParams: () => searchParams,
}));

vi.mock("@/hooks/use-infra-evidence-resource-hub-audit-lineage", () => ({
  useInfraEvidenceResourceHubAuditLineage: () => ({ hub: null, loading: false, loadError: null }),
}));

vi.mock("@/hooks/use-tenant-branding-presentation-query", () => ({
  useTenantBrandingPresentationQuery: () => ({ data: null }),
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
  fetchInfraEvidenceSnapshots: vi.fn(async () => ({
    items: [
      {
        snapshotId: "11111111-1111-1111-1111-111111111111",
        subscriptionId: "sub-1",
        subscriptionName: "Prod",
        capturedUtc: "2026-09-01T12:00:00Z",
        captureStatus: 1,
        resourceCount: 500,
        relationshipCount: 120,
      },
    ],
    totalCount: 1,
    page: 1,
    pageSize: 50,
    hasMore: false,
  })),
  formatInfraEvidenceApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-mermaid-api", () => ({
  fetchInfraEvidenceMermaidPreview: vi.fn(async () => ({
    snapshotId: "11111111-1111-1111-1111-111111111111",
    modes: [
      {
        mode: "executive",
        status: "Partitioned",
        nodeCount: 500,
        edgeCount: 900,
        mermaid: null,
        fallbackArtifacts: [
          {
            key: "executive",
            label: "Executive (executive)",
            status: "Succeeded",
            nodeCount: 120,
            edgeCount: 180,
          },
        ],
      },
    ],
  })),
  fetchInfraEvidenceMermaidRender: vi.fn(async (_snapshotId, query) => ({
    snapshotId: "11111111-1111-1111-1111-111111111111",
    mode: query.mode ?? "executive",
    fallbackKey: query.fallbackKey ?? null,
    status: "Partitioned",
    mermaid: "flowchart LR\n  A-->B",
    metrics: {
      nodeCount: 500,
      edgeCount: 900,
      subgraphCount: 12,
      maxDegree: 20,
      crossSubgraphEdgeCount: 40,
      textSizeBytes: 12000,
      layoutEstimate: 8000,
    },
    fallbackArtifacts: [
      {
        key: "executive",
        label: "Executive (executive)",
        status: "Succeeded",
        nodeCount: 120,
        edgeCount: 180,
      },
    ],
  })),
  downloadInfraEvidenceMermaidPng: vi.fn(async () => ({ usedBrowserFallback: false })),
  formatInfraEvidenceMermaidApiError: (error: unknown) => String(error),
}));

vi.mock("@/components/architecture/ArchitectureDiagramViewer", () => ({
  ArchitectureDiagramViewer: () => <div data-testid="architecture-diagram-viewer-mock" />,
}));

vi.mock("@/lib/use-nav-surface", () => ({
  useNavSurface: () => ({
    layerGuidance: {
      layerBadge: "Advanced operations",
      headline: "Diagrams",
      useWhen: "Render inventory diagrams",
      firstPilotNote: null,
    },
    contextHints: { layerHeaderEnterpriseRankCue: null },
  }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: (): boolean => true,
  useProductionDeskChrome: (): boolean => false,
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" as const }),
}));

vi.mock("@/components/infra-evidence/SecureNowQuestionQueue", () => ({
  SecureNowQuestionQueue: () => null,
  SecureNowQuestionQueueProvider: ({ children }: { children: React.ReactNode }) => children,
  SecureNowQuestionQueueSnapshotPromo: () => null,
  SecureNowQuestionQueueBar: () => null,
  useSecureNowQuestionQueue: () => ({
    drawerOpen: false,
    currentQuestion: null,
  }),
  useSecureNowQuestionSubjectNodeId: () => null,
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const guidedWorkspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => guidedWorkspace,
    useWorkspaceModeOrDefault: () => guidedWorkspace,
  };
});



import {
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_MODE_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PAGE_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PRIMARY_CONTENT_ID,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SKIP_LINK_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SNAPSHOT_LABEL,
} from "@/lib/governance/governance-infrastructure-copy";
import { OPERATOR_FORM_FIELD_LABEL_CLASS } from "@/lib/design-tokens";
import { DiagramsWorkbenchClient } from "./DiagramsWorkbenchClient";

describe("DiagramsWorkbenchClient buyer-polished chrome", () => {
  it("renders skip link, picker sections, and contextual help without mid-page sources (TB-2092)", async () => {
    searchParams = new URLSearchParams("snapshotId=11111111-1111-1111-1111-111111111111");
    render(<DiagramsWorkbenchClient />);

    expect(screen.getByRole("link", { name: GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PRIMARY_CONTENT_ID}`,
    );
    expect(screen.getByTestId("infra-diagrams-page-title")).toHaveTextContent(
      GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PAGE_TITLE,
    );
    expect(screen.getByTestId("governance-infrastructure-diagrams-sources")).toBeInTheDocument();
    expect(screen.queryByTestId("page-contextual-help-button")).not.toBeInTheDocument();
    expect(screen.queryByText("ADVANCED OPERATIONS")).not.toBeInTheDocument();
    expect(await screen.findByTestId("infra-diagrams-snapshot-picker")).toBeInTheDocument();
    expect(await screen.findByTestId("infra-diagrams-export-png")).toBeInTheDocument();
    expect(screen.getByTestId("infra-diagrams-primary-content")).toHaveAttribute(
      "id",
      GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PRIMARY_CONTENT_ID,
    );

    const snapshotLabel = screen.getByText(GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SNAPSHOT_LABEL);
    const modeLabel = screen.getByText(GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_MODE_LABEL);

    expect(snapshotLabel).toHaveClass("font-semibold");
    expect(modeLabel).toHaveClass("font-semibold");

    expect(screen.getByLabelText("Subscription, snapshot, and diagram type selection")).toHaveClass(
      "items-start",
      "md:grid-cols-2",
    );
    expect(screen.getByTestId("infra-diagrams-snapshot-id-readout")).toHaveClass("col-start-1");
  });

  it("hides inline resource id behind disclosure when scoped", async () => {
    searchParams = new URLSearchParams(
      "snapshotId=11111111-1111-1111-1111-111111111111&cloudResourceId=22222222-2222-2222-2222-222222222222",
    );

    render(<DiagramsWorkbenchClient />);

    expect(await screen.findByTestId("infra-diagrams-resource-id-disclosure")).toBeInTheDocument();
    expect(screen.getByTestId("infra-diagrams-resource-scope-banner")).toHaveTextContent("Scoped to resource.");
  });
});
