import { fireEvent, render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { DriftSnapshotEvidenceCoverage } from "./DriftSnapshotEvidenceCoverage";

const { useReport } = vi.hoisted(() => ({ useReport: vi.fn() }));
vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

const pin = "11111111-1111-1111-1111-111111111111";
const other = "22222222-2222-2222-2222-222222222222";
const unavailable = "Recorded evidence coverage could not be verified for this selection.";

function withConflict(reportPin: string, artifactPin: string) {
  return {
    isPending: false,
    isError: false,
    data: {
      snapshotId: reportPin,
      analysisCoverage: {
        state: "incomplete",
        reasonCodes: ["unresolved_evidence_conflict"],
        resourceCoverage: {
          schema: 1,
          evidenceArtifactId: artifactPin,
          state: "incomplete",
          rows: [{
            resourceId: "/recorded/resource",
            resourceName: "Recorded storage account",
            resourceType: "Microsoft.Storage/storageAccounts",
            dimension: "AllowBlobPublicAccess",
            state: "partial",
            reason: "unresolved_evidence_conflict",
            findingCount: null,
          }],
          counts: { partial: 1 },
          omittedRows: 0,
        },
      },
    },
  };
}

describe("DriftSnapshotEvidenceCoverage", () => {
  beforeEach(() => { useReport.mockReset(); });

  it("loads only the selected snapshot on request and does not carry its conflict into a new selection", () => {
    useReport.mockReturnValue(withConflict(pin, pin));
    const view = render(<DriftSnapshotEvidenceCoverage snapshotId={pin} />);
    expect(useReport).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole("button", { name: "Review recorded evidence coverage" }));

    expect(useReport).toHaveBeenCalledWith(pin);
    const panel = screen.getByRole("region", { name: "Recorded evidence coverage" });
    expect(within(panel).getByText("Evidence conflict unresolved")).toBeInTheDocument();
    expect(within(panel).getByText(/Exposure is not established/)).toBeInTheDocument();
    expect(within(panel).getByText(/human judgment, not deterministic proof/)).toBeInTheDocument();
    expect(within(panel).queryByRole("link")).not.toBeInTheDocument();

    view.rerender(<DriftSnapshotEvidenceCoverage snapshotId={other} />);
    expect(screen.queryByText("Recorded storage account")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Review recorded evidence coverage" })).toBeInTheDocument();
  });

  it.each([[other, pin], [pin, other]])("rejects mismatched report or evidence pins (%s, %s)", (reportPin, artifactPin) => {
    useReport.mockReturnValue(withConflict(reportPin, artifactPin));
    render(<DriftSnapshotEvidenceCoverage snapshotId={pin} />);
    fireEvent.click(screen.getByRole("button", { name: "Review recorded evidence coverage" }));
    expect(screen.getByText(unavailable)).toBeInTheDocument();
    expect(screen.queryByText("Recorded storage account")).not.toBeInTheDocument();
  });

  it("does not show coverage from a denied report request", () => {
    useReport.mockReturnValue({ ...withConflict(pin, pin), isError: true });
    render(<DriftSnapshotEvidenceCoverage snapshotId={pin} />);
    fireEvent.click(screen.getByRole("button", { name: "Review recorded evidence coverage" }));
    expect(screen.getByText(unavailable)).toBeInTheDocument();
    expect(screen.queryByText("Evidence conflict unresolved")).not.toBeInTheDocument();
  });
});
