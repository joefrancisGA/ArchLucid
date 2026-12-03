import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { AnalysisCoverageNotice } from "@/components/ui/analysis-coverage-notice";
import { ResourceAnalysisCoverageDetails } from "@/components/ui/resource-analysis-coverage-details";
import { canAssertScopedAbsence, EVIDENCE_CONFLICT_GUIDANCE, type ResourceAnalysisCoverageDetail } from "@/lib/analysis-coverage";

const partial: ResourceAnalysisCoverageDetail = {
  schema: 1,
  state: "incomplete",
  evidenceArtifactId: "44444444-4444-4444-8444-444444444444",
  counts: { unsupported: 2, evaluated_without_findings: 1 },
  omittedRows: 1,
  rows: [
    {
      resourceId: "/observed/preview",
      resourceName: "New service",
      resourceType: "Microsoft.New/preview",
      dimension: null,
      state: "unsupported",
      reason: "capability_unsupported",
      findingCount: null,
      engine: null,
      engineRevision: null,
    },
    {
      resourceId: "/observed/storage",
      resourceName: "Storage account",
      resourceType: "Microsoft.Storage/storageAccounts",
      dimension: "data-protection",
      state: "evaluated_without_findings",
      reason: "verified_evaluation",
      findingCount: 0,
      engine: "baseline",
      engineRevision: 1,
    },
  ],
};

describe("resource analysis coverage presentation", () => {
  it("provides the same literal outcomes in the diagram and assessment views", () => {
    render(
      <>
        <ResourceAnalysisCoverageDetails coverage={partial} />
        <AnalysisCoverageNotice coverage={{ state: "incomplete", freshness: "historical", resourceCoverage: partial }} />
      </>,
    );

    const diagramsAndReports = screen.getAllByTestId("resource-analysis-coverage");
    expect(diagramsAndReports).toHaveLength(2);
    const summary = diagramsAndReports[0].querySelector("summary")!;
    summary.focus();
    expect(summary).toHaveFocus();
    fireEvent.click(summary);
    expect(diagramsAndReports[0]).toHaveAttribute("open");
    for (const panel of diagramsAndReports) {
      expect(within(panel).getByText("Microsoft.New/preview")).toBeInTheDocument();
      expect(within(panel).getByText("Capability unsupported")).toBeInTheDocument();
      expect(within(panel).getByText("Verified evaluation · Findings: 0")).toBeInTheDocument();
      expect(within(panel).getByText("1 additional resource and dimension rows are included only in the totals.")).toBeInTheDocument();
    }
  });

  it("shows the same unresolved Azure Storage status in diagram and assessment panels", () => {
    const conflict: ResourceAnalysisCoverageDetail = {
      ...partial,
      counts: { partial: 1 },
      omittedRows: 0,
      rows: [{
        ...partial.rows[1],
        dimension: "AllowBlobPublicAccess",
        state: "partial",
        reason: "unresolved_evidence_conflict",
        findingCount: 0,
      }],
    };
    const coverage = {
      state: "complete" as const,
      freshness: "historical" as const,
      canAssertAbsence: true,
      resourceCoverage: conflict,
    };
    render(
      <>
        <ResourceAnalysisCoverageDetails coverage={conflict} />
        <AnalysisCoverageNotice coverage={coverage} />
      </>,
    );
    const panels = screen.getAllByTestId("resource-analysis-coverage");
    expect(panels).toHaveLength(2);
    const notice = screen.getByTestId("analysis-coverage");
    expect(within(notice).getByText("Evidence conflict unresolved")).toBeInTheDocument();
    for (const line of EVIDENCE_CONFLICT_GUIDANCE) {
      expect(within(panels[0]).getByText(line)).toBeInTheDocument();
      expect(within(notice).getByText(line)).toBeInTheDocument();
    }
    for (const panel of panels) {
      expect(within(panel).getByText("Unresolved evidence conflict")).toBeInTheDocument();
      expect(within(panel).getByText("AllowBlobPublicAccess")).toBeInTheDocument();
      expect(within(panel).queryByText(/Findings: 0/i)).not.toBeInTheDocument();
    }
    expect(canAssertScopedAbsence(coverage)).toBe(false);
  });

  it("does not show an unresolved row or coverage verdict from another selected capture", () => {
    const conflict: ResourceAnalysisCoverageDetail = {
      ...partial,
      rows: [{ ...partial.rows[1], dimension: "AllowBlobPublicAccess", reason: "unresolved_evidence_conflict" }],
    };
    const selected = "55555555-5555-4555-8555-555555555555";
    const report = { state: "complete", freshness: "current", canAssertAbsence: true, resourceCoverage: conflict };
    const { rerender } = render(
      <>
        <ResourceAnalysisCoverageDetails coverage={conflict} expectedEvidenceArtifactId={selected} />
        <AnalysisCoverageNotice coverage={report} expectedEvidenceArtifactId={selected} />
      </>,
    );

    expect(screen.queryAllByText("AllowBlobPublicAccess")).toHaveLength(0);
    expect(screen.queryByText("Evidence conflict unresolved")).not.toBeInTheDocument();
    expect(screen.getByText("Coverage unverified")).toBeInTheDocument();
    expect(screen.queryByTestId("resource-analysis-coverage")).not.toBeInTheDocument();

    rerender(<AnalysisCoverageNotice coverage={report} expectedEvidenceArtifactId={partial.evidenceArtifactId} />);
    expect(screen.getByText("Evidence conflict unresolved")).toBeInTheDocument();
    expect(screen.getByText("AllowBlobPublicAccess")).toBeInTheDocument();
  });

  it("does not assert absence when the aggregate contradicts a resource coverage gap", () => {
    expect(canAssertScopedAbsence({
      state: "complete", freshness: "current", canAssertAbsence: true, resourceCoverage: partial,
    })).toBe(false);
  });

  it("reports historical records with no resource detail as unverified", () => {
    render(<ResourceAnalysisCoverageDetails coverage={null} />);
    expect(screen.getByText("Per-resource execution detail was not verified for this record.")).toBeInTheDocument();
    expect(screen.queryByTestId("resource-analysis-coverage")).not.toBeInTheDocument();
  });
});
