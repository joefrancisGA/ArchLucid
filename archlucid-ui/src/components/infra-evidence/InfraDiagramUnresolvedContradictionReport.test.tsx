import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { InfraDiagramUnresolvedContradictionReport } from "./InfraDiagramUnresolvedContradictionReport";

const getRunDetailMock = vi.fn();

vi.mock("@/lib/api", () => ({
  getRunDetail: (...args: unknown[]) => getRunDetailMock(...args),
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

describe("InfraDiagramUnresolvedContradictionReport", () => {
  beforeEach(() => {
    getRunDetailMock.mockReset();
  });

  it("mounts structured contradiction rows when coverage and run detail align", async () => {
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