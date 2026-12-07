import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { DiagramReconcileWorkbenchClient } from "./DiagramReconcileWorkbenchClient";

const {
  fetchArchitectureDiagramReconciliationMock,
  useReport,
  getRunDetailMock,
  reportProps,
} = vi.hoisted(() => ({
  fetchArchitectureDiagramReconciliationMock: vi.fn(),
  useReport: vi.fn(),
  getRunDetailMock: vi.fn(),
  reportProps: vi.fn(),
}));

const snapshotId = "11111111-1111-1111-1111-111111111111";
const runId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

let searchParams = new URLSearchParams(`runId=${runId}&snapshotId=${snapshotId}`);

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/governance/infrastructure/diagram-reconcile",
  useSearchParams: () => searchParams,
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" }),
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

vi.mock("@/lib/api", () => ({
  getRunDetail: (...args: unknown[]) => getRunDetailMock(...args),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => false,
}));

vi.mock("@/hooks/use-effective-operator-scope", () => ({
  useEffectiveOperatorScopeRecord: () => ({
    tenantId: "tenant-1",
    workspaceId: "workspace-1",
    projectId: "default",
    workspaceLabel: "",
    projectLabel: "",
  }),
}));

vi.mock("@/lib/operator/operator-run-picker-client", () => ({
  loadProjectRunsMergedWithDemoFallback: vi.fn(async () => ({ items: [], loadError: false })),
}));

vi.mock("@/hooks/use-run-summary-query", () => ({
  useRunSummaryQuery: () => ({
    data: { runId, projectId: "project-1", createdUtc: "2026-01-01T00:00:00Z" },
    isLoading: false,
    isFetching: false,
    failure: null,
    blockedReason: null,
  }),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: vi.fn(async () => ({
    items: [{ snapshotId, subscriptionId: "sub-1", subscriptionName: "Prod", capturedUtc: "2026-01-01T00:00:00Z", resourceCount: 1 }],
    totalCount: 1,
    page: 1,
    pageSize: 50,
    hasMore: false,
  })),
  formatInfraEvidenceApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-diagram-reconcile-api", () => ({
  fetchArchitectureDiagramModel: vi.fn(async () => ({ nodes: [], edges: [] })),
  fetchArchitectureDiagramReconciliation: fetchArchitectureDiagramReconciliationMock,
  fetchAbsentInfrastructureDiagramDocumentationDecisions: vi.fn(async () => []),
  fetchSealedInfrastructureDiagramDocumentationDecisions: vi.fn(async () => []),
  ingestArchitectureDiagram: vi.fn(async () => ({ warnings: [], sourceFingerprints: [], model: { nodes: [], edges: [] } })),
  reconcileArchitectureDiagram: vi.fn(),
  ingestOperationalSecurityFindings: vi.fn(async () => ({ items: [] })),
  lookupOperationalSecurityFindings: vi.fn(),
  saveSealedInfrastructureDiagramDocumentationDecision: vi.fn(),
  formatInfraEvidenceDiagramReconcileApiError: (error: unknown) => String(error),
}));

vi.mock("@/lib/use-nav-surface", () => ({
  useNavSurface: () => ({
    layerGuidance: { layerBadge: "Advanced", headline: "Reconcile", useWhen: "Reconcile", firstPilotNote: null },
    contextHints: { layerHeaderEnterpriseRankCue: null },
  }),
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
    readonly coverage: { evidenceArtifactId: string };
  }) => {
    reportProps(props);
    return <div data-testid="diagram-reconcile-contradiction-report-pin" />;
  },
}));

const conflictResourceCoverage = {
  schema: 1,
  state: "incomplete",
  evidenceArtifactId: snapshotId,
  counts: { partial: 1 },
  omittedRows: 0,
  rows: [
    {
      resourceId: "res-1",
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

describe("DiagramReconcileWorkbenchClient InfraDiagramUnresolvedContradictionReport pin", () => {
  beforeEach(() => {
    searchParams = new URLSearchParams(`runId=${runId}&snapshotId=${snapshotId}`);
    reportProps.mockReset();
    useReport.mockReset();
    getRunDetailMock.mockReset();

    fetchArchitectureDiagramReconciliationMock.mockResolvedValue({
      snapshotId,
      runId,
      rows: [],
      generatedUtc: "2026-01-01T00:00:00Z",
    });

    useReport.mockReturnValue({
      isPending: false,
      isError: false,
      data: {
        snapshotId,
        analysisCoverage: {
          state: "incomplete",
          reasonCodes: ["unresolved_evidence_conflict"],
          resourceCoverage: conflictResourceCoverage,
        },
      },
    });

    getRunDetailMock.mockResolvedValue({
      data: {
        run: { runId, scopeProjectId: "b7f265f8-8a2e-4f04-8ffa-f43adac04930", createdUtc: "2026-01-01T00:00:00Z" },
        findingsSnapshot: {
          checklistCoverage: [
            {
              findingId: "scoped-conflict",
              findingType: "EvidenceContradiction",
              policyRuleId: "unresolved-evidence-contradiction",
              properties: {
                "evidenceContradiction.review.v1": JSON.stringify({
                  schemaVersion: 1,
                  observations: [
                    { value: "true", source: "a", evidenceReference: "r1", provenance: "ObservedFact" },
                    { value: "false", source: "b", evidenceReference: "r2", provenance: "ObservedFact" },
                  ],
                  nextStep: "Compare receipts.",
                }),
              },
            },
          ],
        },
      },
    });
  });

  it("forwards reconciliation snapshotId and runId into unresolved contradiction report", async () => {
    render(<DiagramReconcileWorkbenchClient />);

    await waitFor(() => {
      expect(screen.getByTestId("diagram-reconcile-contradiction-report-pin")).toBeInTheDocument();
    });

    expect(reportProps).toHaveBeenCalled();
    const props = reportProps.mock.calls.at(-1)?.[0] as {
      runId: string;
      snapshotId: string;
      coverage: { evidenceArtifactId: string };
    };
    expect(props.runId).toBe(runId);
    expect(props.snapshotId).toBe(snapshotId);
    expect(props.coverage.evidenceArtifactId).toBe(snapshotId);
  });
});