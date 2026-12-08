import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { DriftSnapshotEvidenceCoverage } from "@/app/(operator)/governance/infrastructure/drift/DriftSnapshotEvidenceCoverage";
import { ResourceHubSnapshotEvidenceContradiction } from "@/app/(operator)/governance/infrastructure/resources/[cloudResourceId]/ResourceHubSnapshotEvidenceContradiction";

const { useReport, reportProps } = vi.hoisted(() => ({
  useReport: vi.fn(),
  reportProps: vi.fn(),
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useReport,
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
    readonly coverage: { evidenceArtifactId?: string } | null;
  }) => {
    reportProps(props);
    return (
      <div
        data-testid="fnd115-contradiction-mount-stub"
        data-run-id={props.runId}
        data-snapshot-id={props.snapshotId}
      />
    );
  },
}));

const pin = "11111111-1111-1111-1111-111111111111";
const runId = "f0011500-0000-4000-8000-000000000001";

function verifiedReport(snapshotId: string) {
  return {
    isPending: false,
    isError: false,
    data: {
      snapshotId,
      analysisCoverage: {
        state: "incomplete",
        reasonCodes: ["unresolved_evidence_conflict"],
        resourceCoverage: {
          schema: 1,
          evidenceArtifactId: snapshotId,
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

describe("FND-115 linked runId contradiction mount parity", () => {
  beforeEach(() => {
    useReport.mockReset();
    reportProps.mockReset();
    useReport.mockReturnValue(verifiedReport(pin));
  });

  it("DriftSnapshotEvidenceCoverage mounts contradiction when linkedRunId is set", () => {
    render(<DriftSnapshotEvidenceCoverage snapshotId={pin} linkedRunId={runId} />);
    fireEvent.click(screen.getByRole("button", { name: "Review recorded evidence coverage" }));

    const stub = screen.getByTestId("fnd115-contradiction-mount-stub");
    expect(stub).toHaveAttribute("data-run-id", runId);
    expect(stub).toHaveAttribute("data-snapshot-id", pin);
    const driftProps = reportProps.mock.calls.at(-1)?.[0] as {
      coverage: { evidenceArtifactId?: string } | null;
    };
    expect(driftProps.coverage?.evidenceArtifactId).toBe(pin);
  });

  it("ResourceHubSnapshotEvidenceContradiction mounts when runId and snapshotId are set", () => {
    render(<ResourceHubSnapshotEvidenceContradiction snapshotId={pin} runId={runId} />);

    const stub = screen.getByTestId("fnd115-contradiction-mount-stub");
    expect(stub).toHaveAttribute("data-run-id", runId);
    expect(stub).toHaveAttribute("data-snapshot-id", pin);
    const hubProps = reportProps.mock.calls.at(-1)?.[0] as {
      coverage: { evidenceArtifactId?: string } | null;
    };
    expect(hubProps.coverage?.evidenceArtifactId).toBe(pin);
  });

  it("ResourceHubSnapshotEvidenceContradiction stays null without runId", () => {
    const { container } = render(<ResourceHubSnapshotEvidenceContradiction snapshotId={pin} runId="" />);
    expect(container.firstChild).toBeNull();
  });
});