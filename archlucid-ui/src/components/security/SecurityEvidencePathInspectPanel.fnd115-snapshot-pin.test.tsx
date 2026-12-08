import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const { useSecurityEvidencePathReportQueryMock, reportProps } = vi.hoisted(() => ({
  useSecurityEvidencePathReportQueryMock: vi.fn(),
  reportProps: vi.fn(),
}));

vi.mock("@/hooks/use-security-evidence-path-report-query", () => ({
  useSecurityEvidencePathReportQuery: useSecurityEvidencePathReportQueryMock,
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
        data-testid="path-inspect-fnd115-contradiction-stub"
        data-run-id={props.runId}
        data-snapshot-id={props.snapshotId}
      />
    );
  },
}));

vi.mock("@/hooks/use-operational-security-finding-detail-query", () => ({
  useOperationalSecurityFindingDetailQuery: () => ({ data: undefined, isLoading: false, isError: false }),
}));

vi.mock("@/hooks/use-security-evidence-path-detail-query", () => ({
  useSecurityEvidencePathDetailQuery: () => ({
    data: {
      pathId: "path-pin",
      snapshotId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      pathKind: "PrivilegePath",
      pathConfidenceBand: "Possible",
      hops: [],
      relatedCutPoints: [],
      routing: [],
      weakestHop: null,
      explanationTemplate: null,
    },
    isLoading: false,
    isError: false,
  }),
}));

vi.mock("@/hooks/use-security-evidence-path-rank-query", () => ({
  useSecurityEvidencePathRankQuery: () => ({ data: null, isLoading: false, isError: false }),
}));

import { SecurityEvidencePathInspectPanel } from "@/components/security/SecurityEvidencePathInspectPanel";

const snapshotId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const linkedRunId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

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

describe("SecurityEvidencePathInspectPanel FND-115 snapshot pin", () => {
  beforeEach(() => {
    useSecurityEvidencePathReportQueryMock.mockReset();
    reportProps.mockReset();
  });

  it("forwards snapshotId and linkedRunId into the contradiction report stub", () => {
    useSecurityEvidencePathReportQueryMock.mockReturnValue({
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

    render(<SecurityEvidencePathInspectPanel findingId={null} pathIdOverride="path-pin" linkedRunId={linkedRunId} />);

    expect(screen.getByTestId("path-inspect-fnd115-contradiction-stub")).toHaveAttribute("data-run-id", linkedRunId);
    expect(screen.getByTestId("path-inspect-fnd115-contradiction-stub")).toHaveAttribute(
      "data-snapshot-id",
      snapshotId,
    );
    expect(useSecurityEvidencePathReportQueryMock).toHaveBeenCalledWith(snapshotId);

    const props = reportProps.mock.calls.at(-1)?.[0] as {
      coverage: { evidenceArtifactId?: string } | null;
    };
    expect(props.coverage?.evidenceArtifactId).toBe(snapshotId);
  });
});