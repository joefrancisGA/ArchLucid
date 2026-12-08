import { act, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { InfraDiagramUnresolvedContradictionReport } from "./InfraDiagramUnresolvedContradictionReport";

const getRunDetailMock = vi.fn();
const caseLinkMock = vi.fn();

vi.mock("@/lib/api", () => ({
  getRunDetail: (...args: unknown[]) => getRunDetailMock(...args),
}));

vi.mock("@/lib/findings/use-evidence-contradiction-engineering-case-link", () => ({
  useEvidenceContradictionEngineeringCaseLink: (...args: unknown[]) => caseLinkMock(...args),
}));

const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";
const snapshotId = "10000000-0000-0000-0000-000000000001";
const coverage = {
  schema: 1,
  state: "incomplete",
  evidenceArtifactId: snapshotId,
  counts: {},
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

const previousRunDetail = {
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
};

describe("InfraDiagramUnresolvedContradictionReport", () => {
  beforeEach(() => {
    getRunDetailMock.mockReset();
    caseLinkMock.mockReset();
    caseLinkMock.mockReturnValue({ href: null });
  });

  it("mounts structured contradiction rows when coverage and run detail align", async () => {
    getRunDetailMock.mockResolvedValue(previousRunDetail);

    render(
      <InfraDiagramUnresolvedContradictionReport
        runId={runId}
        snapshotId={snapshotId}
        coverage={coverage}
      />,
    );

    await waitFor(() => {
      expect(screen.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeInTheDocument();
    });
    expect(screen.getByText("Neither exposure nor absence of exposure is established.")).toBeInTheDocument();
    expect(screen.getByText("Ask an authorized reviewer to compare both receipts.")).toBeInTheDocument();
  });

  it("mounts an engineering case link when the authorized case endpoint resolves", async () => {
    getRunDetailMock.mockResolvedValue(previousRunDetail);
    caseLinkMock.mockReturnValue({ href: "/api/proxy/v1/engineering/impacts" });

    render(
      <InfraDiagramUnresolvedContradictionReport
        runId={runId}
        snapshotId={snapshotId}
        coverage={coverage}
      />,
    );

    await waitFor(() => {
      expect(screen.getByRole("link", { name: "Open engineering case impacts" })).toBeInTheDocument();
    });
    expect(caseLinkMock).toHaveBeenCalledWith(runId, "scoped-conflict", snapshotId);
  });

  it("hides the previous snapshot's report while the next matching assessment loads", async () => {
    const nextSnapshot = "20000000-0000-0000-0000-000000000002";
    const nextRun = "c3064e60-85f6-41af-96d6-e8374e7b60b7";
    const previous = previousRunDetail;
    let completeNext!: (value: typeof previous) => void;
    getRunDetailMock.mockResolvedValueOnce(previous).mockReturnValueOnce(
      new Promise<typeof previous>((resolve) => {
        completeNext = resolve;
      }),
    );
    const { rerender } = render(
      <InfraDiagramUnresolvedContradictionReport runId={runId} snapshotId={snapshotId} coverage={coverage} />,
    );
    expect(await screen.findByText(reviewPayload.nextStep)).toBeInTheDocument();

    rerender(<InfraDiagramUnresolvedContradictionReport
      runId={nextRun}
      snapshotId={nextSnapshot}
      coverage={{ ...coverage, evidenceArtifactId: nextSnapshot }}
    />);
    expect(getRunDetailMock).toHaveBeenLastCalledWith(nextRun);
    expect(screen.queryByText(reviewPayload.nextStep)).not.toBeInTheDocument();

    const nextStep = "Check the new snapshot's receipt.";
    await act(async () => completeNext({ data: {
      run: { ...previous.data.run, runId: nextRun },
      findingsSnapshot: { checklistCoverage: previous.data.findingsSnapshot.checklistCoverage.map((row) => ({
        ...row,
        properties: { "evidenceContradiction.review.v1": JSON.stringify({ ...reviewPayload, nextStep }) },
      })) },
    } }));
    expect(screen.getByText(nextStep)).toBeInTheDocument();
  });

  it("renders nothing when the selected snapshot does not match coverage", () => {
    render(
      <InfraDiagramUnresolvedContradictionReport
        runId={runId}
        snapshotId="20000000-0000-0000-0000-000000000002"
        coverage={coverage}
      />,
    );

    expect(screen.queryByTestId("infra-diagram-unresolved-contradiction-report")).toBeNull();
    expect(getRunDetailMock).not.toHaveBeenCalled();
  });
});