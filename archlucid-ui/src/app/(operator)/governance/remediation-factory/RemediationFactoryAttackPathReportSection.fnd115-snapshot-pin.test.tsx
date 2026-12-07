import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RemediationFactoryAttackPathReportSection } from "./RemediationFactoryAttackPathReportSection";

const { reportProps } = vi.hoisted(() => ({
  reportProps: vi.fn(),
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
    readonly coverage: { evidenceArtifactId?: string } | null | undefined;
  }) => {
    reportProps(props);
    return (
      <div
        data-testid="attack-path-fnd115-contradiction-stub"
        data-run-id={props.runId}
        data-snapshot-id={props.snapshotId}
      />
    );
  },
}));

const snapshotId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const linkedRunId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

describe("RemediationFactoryAttackPathReportSection FND-115 snapshot pin", () => {
  beforeEach(() => {
    reportProps.mockReset();
  });

  it("forwards snapshotId and linkedRunId into the contradiction report stub", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
        linkedRunId={linkedRunId}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        awaitingRankedSnapshot={false}
        showRankedSnapshotHint={false}
        reportQuery={{
          isLoading: false,
          isError: false,
          isFetching: false,
          isSuccess: true,
          refetch: vi.fn(),
          data: {
            snapshotId,
            analysisCoverage: {
              state: "incomplete",
              canAssertAbsence: false,
              freshness: "historical",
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [],
          },
        }}
      />,
    );

    const stub = screen.getByTestId("attack-path-fnd115-contradiction-stub");
    expect(stub).toHaveAttribute("data-run-id", linkedRunId);
    expect(stub).toHaveAttribute("data-snapshot-id", snapshotId);

    const props = reportProps.mock.calls.at(-1)?.[0] as {
      coverage: { evidenceArtifactId?: string } | null | undefined;
    };
    expect(props.coverage?.evidenceArtifactId).toBe(snapshotId);
  });
});