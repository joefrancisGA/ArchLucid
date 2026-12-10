import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  formatRemediationFactoryAttackPathOverflowLine,
  remediationFactoryWholePathCount,
} from "@/lib/remediation-factory/remediation-factory-attack-path-overflow-honesty-copy";
import { proxyJsonGet } from "@/lib/proxy-json-client";
import { fetchSecurityEvidencePathAttackPathReport } from "@/lib/security-evidence-path-api";

import { RemediationFactoryAttackPathReportSection } from "./RemediationFactoryAttackPathReportSection";

vi.mock("@/lib/proxy-json-client", () => ({
  proxyJsonGet: vi.fn(),
}));

vi.mock("@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport", () => ({
  InfraDiagramUnresolvedContradictionReport: (props: {
    readonly runId: string;
    readonly snapshotId: string;
  }) => (
    <div
      data-testid="attack-path-fnd115-contradiction-stub"
      data-run-id={props.runId}
      data-snapshot-id={props.snapshotId}
    />
  ),
}));

const snapshotId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const confirmedPathId = "11111111-1111-1111-1111-111111111111";
const possiblePathId = "22222222-2222-2222-2222-222222222222";
const nsgPathId = "33333333-3333-3333-3333-333333333333";

function baseRankSummary(
  pathId: string,
  band: string,
  kind: string,
  stateAwarePathAuthority: Record<string, unknown> | null = null,
) {
  return {
    pathId,
    snapshotId,
    rankOrder: 1,
    ruleVersion: "v1",
    technicalExposureScore: 1,
    privilegeDepthScore: 1,
    blastRadiusScore: 1,
    businessConsequenceScore: null,
    confidenceBandScore: 1,
    compositeSortScore: 1,
    explanationSummary: "summary",
    pathKind: kind,
    pathConfidenceBand: band,
    computedUtc: "2026-01-01T00:00:00Z",
    relatedCutPoints: [],
    stateAwarePathAuthority,
  };
}

describe("RemediationFactoryAttackPathReportSection", () => {
  it("renders confirmed privilege path under vulnerable only", () => {
    const onSelectPath = vi.fn();

    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
        selectedPathId={null}
        onSelectPath={onSelectPath}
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
            vulnerableAttackPaths: [baseRankSummary(confirmedPathId, "Confirmed", "Privilege")],
            unevaluatedGroups: [],
          },
        }}
      />,
    );

    expect(screen.getByText("Vulnerable attack paths")).toBeInTheDocument();
    expect(screen.getByTestId("attack-path-report-authority-temporal-limit")).toHaveTextContent("do not verify");

    const row = screen.getByTestId(`security-evidence-ranked-path-row-${confirmedPathId}`);
    expect(row).toHaveTextContent("Exposed on the network. Deep privilege.");
    expect(row).not.toHaveTextContent("summary");
    expect(row).not.toHaveTextContent("Show sort key");
    expect(screen.getByTestId("remediation-factory-ranked-paths-scope")).toHaveTextContent("Recorded rank");
    expect(screen.getByTestId("attack-path-report-section")).not.toHaveTextContent("composite sort");
    expect(screen.getByTestId("attack-path-report-section")).not.toHaveTextContent("1.0000");

    fireEvent.click(screen.getByTestId(`security-evidence-path-rank-rule-${confirmedPathId}`));
    expect(row).toHaveTextContent("summary");

    expect(screen.queryByText("Could not be fully evaluated")).toBeInTheDocument();
    expect(screen.getByTestId("attack-path-report-unevaluated-empty")).toBeInTheDocument();
  });

  it("withholds exposure reader copy on vulnerable rows when path authority suppresses claims", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [
              {
                ...baseRankSummary(confirmedPathId, "Confirmed", "Privilege", {
                  authorizesExecution: false,
                  suppressAuthoritativeExposureClaims: true,
                  exposureClaimMode: "withhold",
                }),
                explanationSummary: "Exposed on the network. Deep privilege.",
              },
            ],
            unevaluatedGroups: [],
          },
        }}
      />,
    );

    const row = screen.getByTestId(`security-evidence-ranked-path-row-${confirmedPathId}`);
    expect(row).not.toHaveTextContent("Exposed on the network");
    expect(screen.getByTestId("security-evidence-path-authority-withhold")).toBeInTheDocument();
  });

  it("renders possible path only under could not be fully evaluated", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "control-plane-only-no-observed-traffic",
                whyText:
                  "The control plane allows this path. Observed traffic was not collected, so the path is not listed as vulnerable.",
                pathCount: 1,
                pathIds: [possiblePathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.getByText(/Observed traffic was not collected/)).toBeInTheDocument();
    expect(screen.getByTestId(`attack-path-report-path-link-${possiblePathId}`)).toBeInTheDocument();
    expect(screen.getByTestId("attack-path-report-vulnerable-empty")).toBeInTheDocument();
  });

  it("shows nsg gap group with path link", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "nsg-not-collected-or-unassociated",
                whyText:
                  "A subnet on this path has no collected network security rules, so reachability was not fully evaluated.",
                pathCount: 1,
                pathIds: [nsgPathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.getByText(/no collected network security rules/)).toBeInTheDocument();
    expect(screen.getByTestId(`attack-path-report-path-link-${nsgPathId}`)).toBeInTheDocument();
  });

  it("shows max paths coverage without path link", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "search-stopped-max-paths",
                whyText: "Path search stopped after 20 paths. Later paths in that engine were not enumerated.",
                pathCount: null,
                pathIds: [],
                engineName: "Privilege",
                limitValue: 20,
                pathsEmitted: 20,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.getByText(/Engine: Privilege/)).toBeInTheDocument();
    expect(screen.getByText(/Paths emitted: 20/)).toBeInTheDocument();
    expect(screen.queryByTestId(/attack-path-report-path-link-/)).not.toBeInTheDocument();
  });

  it("selects path from unevaluated link", () => {
    const onSelectPath = vi.fn();

    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
        selectedPathId={null}
        onSelectPath={onSelectPath}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "control-plane-only-no-observed-traffic",
                whyText: "control plane",
                pathCount: 1,
                pathIds: [possiblePathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    fireEvent.click(screen.getByTestId(`attack-path-report-path-link-${possiblePathId}`));
    expect(onSelectPath).toHaveBeenCalledWith(possiblePathId);
  });

  it("does not describe a non-finite path remainder as NaN more paths", () => {
    expect(formatRemediationFactoryAttackPathOverflowLine(Number.NaN)).toBe("");
  });

  it("does not mount an empty overflow line for a fractional path remainder", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "control-plane-only-no-observed-traffic",
                whyText: "control plane",
                pathCount: 1.2,
                pathIds: [possiblePathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.queryByTestId("attack-path-report-overflow-honesty")).not.toBeInTheDocument();
  });

  it("keeps an overflow line when stored paths exceed the links", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "control-plane-only-no-observed-traffic",
                whyText: "control plane",
                pathCount: 6,
                pathIds: [possiblePathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.getByTestId("attack-path-report-overflow-honesty")).toHaveTextContent("5 more stored paths");
  });

  it("does not print a fractional stored path count", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
            vulnerableAttackPaths: [],
            unevaluatedGroups: [
              {
                reasonCode: "control-plane-only-no-observed-traffic",
                whyText: "control plane",
                pathCount: 1.2,
                pathIds: [possiblePathId],
                engineName: null,
                limitValue: null,
                pathsEmitted: null,
              },
            ],
          },
        }}
      />,
    );

    expect(screen.queryByText("1.2")).not.toBeInTheDocument();
    expect(screen.getByTestId("attack-path-report-stored-path-count")).toHaveTextContent("1");
    expect(remediationFactoryWholePathCount(6, 1)).toBe(6);
    expect(remediationFactoryWholePathCount(null, 1)).toBe(1);
    expect(screen.getByTestId(`attack-path-report-path-link-${possiblePathId}`)).toBeInTheDocument();
  });

  it("does not send omitted attack paths to a table below", () => {
    expect(formatRemediationFactoryAttackPathOverflowLine(1)).toBe(
      "and 1 more stored path is not listed on this row.",
    );
    expect(formatRemediationFactoryAttackPathOverflowLine(5)).toBe(
      "and 5 more stored paths are not listed on this row.",
    );
  });

  it.each([
    ["omitted", "Coverage unverified"],
    ["unknown", "Coverage unverified"],
    ["incomplete", "Coverage incomplete"],
    ["failed", "Analysis failed"],
    ["complete", "Historical coverage complete"],
  ] as const)("explains %s coverage on an empty serialized report", async (state, label) => {
    // Match the serialized report/export shape. Exercise the same mapper the operator page uses.
    vi.mocked(proxyJsonGet).mockResolvedValue(JSON.parse(JSON.stringify({
      snapshotId,
      analysisCoverage: state === "omitted" ? undefined : {
        state, freshness: "historical", canAssertAbsence: state === "complete",
      },
      vulnerableAttackPaths: [],
      unevaluatedGroups: [],
    })));
    const report = await fetchSecurityEvidencePathAttackPathReport(snapshotId);
    expect(report).not.toBeNull();

    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
          data: report,
        }}
      />,
    );

    expect(screen.getByTestId("analysis-coverage")).toHaveTextContent(label);
    const empty = screen.getByTestId("attack-path-report-diagram-filter-empty");
    expect(empty).toHaveTextContent(
      state === "complete"
        ? "This attack path report stored no vulnerable paths and no unevaluated groups."
        : "Analysis coverage does not establish that no vulnerable paths exist.",
    );
    if (state !== "complete") {
      expect(screen.getByTestId("attack-path-report-vulnerable-empty")).toHaveTextContent(
        "No vulnerable paths are available to display. This does not establish their absence.",
      );
      expect(screen.getByTestId("attack-path-report-unevaluated-empty")).toHaveTextContent(
        "No unevaluated groups were recorded. Coverage can still be incomplete.",
      );
      expect(screen.getByTestId("attack-path-report-section")).not.toHaveTextContent("No vulnerable paths were found");
    }
    expect(empty).not.toHaveTextContent("Inventory diagram");
    expect(empty).not.toHaveTextContent("diagram filter");
  });

  it("keeps a confirmed path visible when the report and its download record a required-path-engine failure", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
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
              state: "failed", canAssertAbsence: false, freshness: "historical",
              reasonCodes: ["failed"], missingSources: ["path_engines"],
            },
            vulnerableAttackPaths: [baseRankSummary(confirmedPathId, "Confirmed", "Privilege")],
            unevaluatedGroups: [],
          },
        }}
      />,
    );

    expect(screen.getByTestId("analysis-coverage")).toHaveTextContent(/failed/i);
    expect(screen.getByTestId(`security-evidence-ranked-path-row-${confirmedPathId}`)).toBeInTheDocument();
    expect(screen.getByTestId("attack-path-report-section")).not.toHaveTextContent("No vulnerable paths were found");
  });

  it("mounts FND-115 contradiction report when linkedRunId is provided", () => {
    render(
      <RemediationFactoryAttackPathReportSection
        snapshotId={snapshotId}
        linkedRunId="bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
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
    expect(stub.getAttribute("data-run-id")).toBe("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    expect(stub.getAttribute("data-snapshot-id")).toBe(snapshotId);
  });
});
