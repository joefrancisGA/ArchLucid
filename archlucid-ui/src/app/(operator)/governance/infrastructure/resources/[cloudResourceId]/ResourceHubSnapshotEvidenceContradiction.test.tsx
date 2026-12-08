import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ResourceHubSnapshotEvidenceContradiction } from "./ResourceHubSnapshotEvidenceContradiction";

const { useReport, reportProps, getRunDetailMock } = vi.hoisted(() => ({
  useReport: vi.fn(),
  reportProps: vi.fn(),
  getRunDetailMock: vi.fn(),
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
    readonly coverage: { evidenceArtifactId: string };
  }) => {
    reportProps(props);
    return <div data-testid="infra-diagram-unresolved-contradiction-report" />;
  },
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

vi.mock("@/lib/api", () => ({
  getRunDetail: (...args: unknown[]) => getRunDetailMock(...args),
}));

const snapshotId = "11111111-1111-1111-1111-111111111111";
const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";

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

const reviewPayload = {
  schemaVersion: 1,
  observations: [
    { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
    { value: "false", source: "capture-b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
  ],
  nextStep: "Ask an authorized reviewer to compare both receipts.",
};

describe("ResourceHubSnapshotEvidenceContradiction", () => {
  beforeEach(() => {
    useReport.mockReset();
    getRunDetailMock.mockReset();
    reportProps.mockReset();
  });

  it("renders nothing while coverage is loading", () => {
    useReport.mockReturnValue({ isPending: true, isError: false, data: undefined });

    const { container } = render(
      <ResourceHubSnapshotEvidenceContradiction snapshotId={snapshotId} runId={runId} />,
    );

    expect(container).toBeEmptyDOMElement();
    expect(getRunDetailMock).not.toHaveBeenCalled();
  });

  it("mounts the contradiction report when verified coverage and run detail align", async () => {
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
              properties: { "evidenceContradiction.review.v1": JSON.stringify(reviewPayload) },
            },
          ],
        },
      },
    });

    render(<ResourceHubSnapshotEvidenceContradiction snapshotId={snapshotId} runId={runId} />);

    await waitFor(() => {
      expect(screen.getByTestId("infra-diagram-unresolved-contradiction-report")).toBeInTheDocument();
    });
    expect(reportProps).toHaveBeenCalled();
    const props = reportProps.mock.calls.at(-1)?.[0] as {
      snapshotId: string;
      runId: string;
      coverage: { evidenceArtifactId: string };
    };
    expect(props.snapshotId).toBe(snapshotId);
    expect(props.runId).toBe(runId);
    expect(props.coverage.evidenceArtifactId).toBe(snapshotId);
  });
});