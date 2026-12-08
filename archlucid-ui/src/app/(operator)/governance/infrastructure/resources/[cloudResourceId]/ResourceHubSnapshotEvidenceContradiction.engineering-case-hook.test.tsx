import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ResourceHubSnapshotEvidenceContradiction } from "./ResourceHubSnapshotEvidenceContradiction";

const { useReport, getRunDetailMock, caseLinkMock } = vi.hoisted(() => ({
  useReport: vi.fn(),
  getRunDetailMock: vi.fn(),
  caseLinkMock: vi.fn(),
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

vi.mock("@/lib/api", () => ({
  getRunDetail: (...args: unknown[]) => getRunDetailMock(...args),
}));

vi.mock("@/lib/findings/use-evidence-contradiction-engineering-case-link", () => ({
  useEvidenceContradictionEngineeringCaseLink: (...args: unknown[]) => caseLinkMock(...args),
}));

const snapshotId = "11111111-1111-1111-1111-111111111111";
const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";
const findingId = "scoped-conflict";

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

describe("ResourceHubSnapshotEvidenceContradiction engineering case hook", () => {
  beforeEach(() => {
    useReport.mockReset();
    getRunDetailMock.mockReset();
    caseLinkMock.mockReset();
    caseLinkMock.mockReturnValue({ href: "/governance/infrastructure/engineering-coverage-impacts" });
  });

  it("requests engineering case link with runId, findingId, and snapshotId", async () => {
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
              findingId,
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

    render(<ResourceHubSnapshotEvidenceContradiction snapshotId={snapshotId} runId={runId} />);

    await waitFor(() => {
      expect(screen.getByRole("link", { name: "Open engineering case impacts" })).toBeInTheDocument();
    });
    expect(caseLinkMock).toHaveBeenCalledWith(runId, findingId, snapshotId);
  });
});