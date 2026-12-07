import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { DriftSnapshotEvidenceCoverage } from "./DriftSnapshotEvidenceCoverage";

const { useReport, reportProps } = vi.hoisted(() => ({
  useReport: vi.fn(),
  reportProps: vi.fn(),
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: { readonly runId: string; readonly snapshotId: string }) => {
    reportProps(props);
    return <div data-testid="drift-contradiction-report-stub" />;
  },
}));

const snapshotId = "22222222-2222-2222-2222-222222222222";
const linkedRunId = "f0011500-0000-4000-8000-000000000002";

describe("DriftSnapshotEvidenceCoverage contradiction snapshot pin", () => {
  beforeEach(() => {
    useReport.mockReset();
    reportProps.mockReset();
  });

  it("forwards snapshotId and linkedRunId into contradiction report", async () => {
    useReport.mockReturnValue({
      isPending: false,
      isError: false,
      data: {
        snapshotId,
        analysisCoverage: {
          state: "incomplete",
          reasonCodes: ["unresolved_evidence_conflict"],
          resourceCoverage: {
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
          },
        },
      },
    });

    render(<DriftSnapshotEvidenceCoverage snapshotId={snapshotId} linkedRunId={linkedRunId} />);
    fireEvent.click(screen.getByRole("button", { name: "Review recorded evidence coverage" }));

    await waitFor(() => {
      expect(screen.getByTestId("drift-contradiction-report-stub")).toBeInTheDocument();
    });

    const props = reportProps.mock.calls.at(-1)?.[0] as {
      snapshotId: string;
      runId: string;
      coverage: { evidenceArtifactId: string };
    };
    expect(props.snapshotId).toBe(snapshotId);
    expect(props.runId).toBe(linkedRunId);
    expect(props.coverage.evidenceArtifactId).toBe(snapshotId);
  });
});