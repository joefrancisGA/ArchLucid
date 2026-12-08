import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

const searchParamsMock = vi.hoisted(() => vi.fn(() => new URLSearchParams()));

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-1",
  useRouter: () => ({ refresh: vi.fn(), push: vi.fn(), replace: vi.fn() }),
  useSearchParams: () => searchParamsMock(),
}));

import type { ManifestSummary } from "@/types/authority";
import type { ManifestFeasibilityVerdict } from "@/types/feasibility-verdict";

import { BUYER_MANIFEST_DELIVERABLES_HEADING } from "@/lib/buyer/buyer-polish-copy";

import { RunDetailArtifactsExportsSection } from "./RunDetailArtifactsExportsSection";

const exportHarness = vi.hoisted(() => {
  const harness: {
    download: ReturnType<typeof vi.fn>;
    reject: ((reason?: unknown) => void) | undefined;
    reset: () => void;
  } = {
    download: vi.fn(),
    reject: undefined,
    reset: () => {
      harness.download.mockClear();
      harness.reject = undefined;
    },
  };

  harness.download.mockImplementation(
    () =>
      new Promise<void>((_resolve, reject) => {
        harness.reject = reject;
      }),
  );

  return harness;
});

const showErrorMock = vi.hoisted(() => vi.fn());
const historyQueryMock = vi.hoisted(() => vi.fn());
vi.mock("@/hooks/use-run-export-history-query", () => ({
  useRunExportHistoryQuery: historyQueryMock,
}));

beforeEach(() => {
  searchParamsMock.mockReturnValue(new URLSearchParams());
  historyQueryMock.mockReset();
  historyQueryMock.mockReturnValue({
    careerBlockedReason: null, failure: null, blockedReason: null, isFetching: false,
  });
  goldenManifestProps.lastExportBlockedReason = null;
});

vi.mock("@/lib/api/downloads-blob-trigger-run-export", () => ({
  downloadRunExportZip: exportHarness.download,
}));

vi.mock("@/lib/toast", () => ({
  showError: showErrorMock,
}));

vi.mock("@/components/ExportTrackedAnchor", () => ({
  ExportTrackedAnchor: ({
    children,
    href,
    ...rest
  }: {
    children: React.ReactNode;
    href: string;
    [key: string]: unknown;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

const goldenManifestProps = vi.hoisted(() => ({
  lastExportBlockedReason: null as string | null,
}));

vi.mock("@/components/GoldenManifestExportMenu", () => ({
  GoldenManifestExportMenu: (props: { exportBlockedReason?: string | null }) => {
    goldenManifestProps.lastExportBlockedReason = props.exportBlockedReason ?? null;
    return <div data-testid="golden-manifest-export-menu" />;
  },
}));

vi.mock("@/components/ConsultingDocxExportButton", () => ({
  ConsultingDocxExportButton: (props: { deliverablesExportBlockedReason?: string | null }) => (
    <div
      data-testid="consulting-docx-export-stub"
      data-deliverables-blocked={props.deliverablesExportBlockedReason ?? ""}
    />
  ),
}));

vi.mock("@/components/ReviewBoardWhitelabelConsultingExportButton", () => ({
  ReviewBoardWhitelabelConsultingExportButton: (props: { deliverablesExportBlockedReason?: string | null }) => (
    <div
      data-testid="whitelabel-consulting-export-stub"
      data-deliverables-blocked={props.deliverablesExportBlockedReason ?? ""}
    />
  ),
}));

vi.mock("@/components/ExportTerraformAdvisoryButton", () => ({
  ExportTerraformAdvisoryButton: (props: { deliverablesExportBlockedReason?: string | null }) => (
    <div
      data-testid="terraform-advisory-export-stub"
      data-deliverables-blocked={props.deliverablesExportBlockedReason ?? ""}
    />
  ),
}));

vi.mock("@/components/runs/RunScopedAuditExportButton", () => ({
  RunScopedAuditExportButton: ({ runId }: { runId: string }) => (
    <div data-testid="run-scoped-audit-export" data-run-id={runId} />
  ),
}));

beforeAll(() => {
  globalThis.ResizeObserver = class {
    observe(): void {}

    unobserve(): void {}

    disconnect(): void {}
  } as unknown as typeof ResizeObserver;
});

const hardInfeasibleVerdict: ManifestFeasibilityVerdict = {
  kind: "HardInfeasible",
  summary: "Required controls cannot be satisfied.",
};

const manifestSummary: ManifestSummary = {
  manifestId: "manifest-1",
  runId: "run-1",
  createdUtc: "2026-06-08T00:00:00Z",
  manifestHash: "hash",
  ruleSetId: "pack",
  ruleSetVersion: "1",
  decisionCount: 0,
  warningCount: 0,
  unresolvedIssueCount: 1,
  status: "Committed",
  feasibilityVerdict: hardInfeasibleVerdict,
};

describe("RunDetailArtifactsExportsSection", () => {
  it("uses Deliverables title and starts expanded in operator shell", () => {
    const { container } = render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByText(BUYER_MANIFEST_DELIVERABLES_HEADING)).toBeInTheDocument();
    expect(screen.queryByText("Artifacts & exports")).not.toBeInTheDocument();
    expect(screen.getByText(/decisions, findings, and supporting evidence for this review/i)).toBeInTheDocument();
    expect(screen.queryByText(/manifest/i)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Download architecture review report (DOCX)" })).toBeInTheDocument();
    expect(container.querySelector("details")).toHaveAttribute("open");
  });

  it("uses Deliverables title and starts collapsed in buyer-polished shell", () => {
    const { container } = render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByText(BUYER_MANIFEST_DELIVERABLES_HEADING)).toBeInTheDocument();
    expect(container.querySelector("details")).not.toHaveAttribute("open");
  });

  it("surfaces decision receipt in deliverables when verdict is infeasible", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByText(/decision delivered — design not feasible/i)).toBeInTheDocument();
    expect(screen.getAllByTestId("decision-receipt-export")).toHaveLength(2);
  });

  it("does not surface decision receipt when verdict is feasible", () => {
    const feasibleSummary: ManifestSummary = {
      ...manifestSummary,
      feasibilityVerdict: {
        kind: "Feasible",
        summary: "All required controls satisfied.",
      },
    };

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={feasibleSummary}
        manifestSummary={feasibleSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.queryByTestId("decision-receipt-export")).not.toBeInTheDocument();
    expect(screen.getByTestId("run-deliverables-sealed-empty-state")).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Finalize this review" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reload" })).toBeInTheDocument();
    expect(screen.getByTestId("run-scoped-audit-export")).toHaveAttribute("data-run-id", "run-1");
  });

  it("uses decision-receipt empty for soft infeasible pre-finalize verdict override", () => {
    const softInfeasibleVerdict: ManifestFeasibilityVerdict = {
      kind: "SoftInfeasible",
      summary: "Remediation required before proceed.",
    };

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={null}
        manifestSummary={null}
        trustEvidenceCard={null}
        feasibilityVerdict={softInfeasibleVerdict}
      />,
    );

    expect(screen.getByText(/decision delivered — design not feasible/i)).toBeInTheDocument();
    expect(screen.getByText(/soft infeasible is a bounded envelope decision/i)).toBeInTheDocument();
    expect(screen.queryByTestId("run-deliverables-pending-finalize-empty-state")).not.toBeInTheDocument();
  });

  it("demotes pending-finalize deliverables CTA when Do this next owns the page primary", () => {
    const feasibleSummary: ManifestSummary = {
      ...manifestSummary,
      status: "Draft",
      feasibilityVerdict: {
        kind: "Feasible",
        summary: "All required controls satisfied.",
      },
    };

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={feasibleSummary}
        manifestSummary={feasibleSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByRole("link", { name: "Finalize this review" })).toBeInTheDocument();
  });

  it("renders Report problem when deliverables API load fails (TB-791)", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={{
          correlationId: "corr-artifacts-503",
          message: "Deliverables list could not be loaded.",
          problem: { title: "Service unavailable", detail: "Try again later." },
          httpStatus: 503,
          retryAfterSeconds: null,
        }}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByTestId("report-problem-trigger")).toBeInTheDocument();
  });

  it("renders Report problem when deliverables response is malformed (TB-791)", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed="Expected array at items[] but received object."
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByTestId("fatal-page-report-problem-row")).toBeInTheDocument();
    expect(screen.getByTestId("report-problem-trigger")).toBeInTheDocument();
  });

  it("labels missing architecture request JSON without a download button", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByTestId("run-detail-architecture-request-json-not-stored")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Download Request JSON/i })).not.toBeInTheDocument();
  });

  it("disables architecture review report download for curated sample reviews", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="customer-intake-modernization"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        usedStaticDemoRun
        deliverablesDefaultOpen
      />,
    );

    const download = screen.getByRole("button", { name: "Download architecture review report (DOCX)" });
    expect(download).toBeDisabled();
    expect(screen.queryByRole("link", { name: "Download architecture review report (DOCX)" })).not.toBeInTheDocument();
    expect(
      screen.getByText(/Downloads aren't available for this sample review/i),
    ).toBeInTheDocument();
  });

  it("shows the server's Career block and stored engine evidence without attempting a ZIP download", () => {
    exportHarness.reset();
    historyQueryMock.mockReturnValue({
      careerBlockedReason: "Only 12 catalog engines produced findings.",
      failure: null, blockedReason: null, isFetching: false,
    });
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        enginesSucceeded={12}
        findingsSnapshot={{
          findings: [{ engineType: "inventory" }],
          engineFailures: [{ engineType: "coverage", exceptionMessage: "private detail" }],
        }}
      />,
    );

    const button = screen.getByRole("button", { name: "Download review export (ZIP)" });
    expect(button).toBeDisabled();
    expect(button).toHaveAccessibleDescription("Only 12 catalog engines produced findings.");
    expect(screen.getByText("Recorded engine coverage used for export: 12.")).toBeInTheDocument();
    expect(screen.getByText("inventory")).toBeInTheDocument();
    expect(screen.getByText("coverage")).toBeInTheDocument();
    expect(screen.queryByText("private detail")).not.toBeInTheDocument();
    expect(historyQueryMock).toHaveBeenCalledWith("run-1", { enabled: true });
    fireEvent.click(button);
    expect(exportHarness.download).not.toHaveBeenCalled();
  });

  it("does not disable the ZIP when export history cannot be read for unrelated reasons", () => {
    historyQueryMock.mockReturnValue({
      careerBlockedReason: null, failure: { message: "Gateway unavailable" }, blockedReason: null, isFetching: false,
    });
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    const button = screen.getByRole("button", { name: "Download review export (ZIP)" });
    expect(button).toBeEnabled();
    expect(button).toHaveAccessibleDescription(/could not be checked in advance/);
  });

  it("does not surface a prior review export failure after navigation", async () => {
    exportHarness.reset();
    showErrorMock.mockClear();

    const { rerender } = render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: "Download review export (ZIP)" }));
    expect(screen.getByRole("button", { name: "Downloading…" })).toBeDisabled();

    rerender(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-2"
        runId="run-2"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    exportHarness.reject?.(new Error("prior review export failed"));

    await Promise.resolve();
    await Promise.resolve();
    expect(showErrorMock).not.toHaveBeenCalled();
  });

  it("shows assessment correction export affordance when sealed pins validate (tabbed deliverables)", () => {
    const descriptorSha256 = "b".repeat(64);
    const assessmentId = "22222222-2222-2222-2222-222222222222";

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId={assessmentId}
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={{ ...manifestSummary, manifestHash: descriptorSha256 }}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        assessmentCorrectionAssessmentId={assessmentId}
        assessmentCorrectionDescriptorSha256={descriptorSha256}
      />,
    );

    expect(screen.getByTestId("run-detail-assessment-correction-export-affordance")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-assessment-correction-export-link")).toHaveAttribute(
      "href",
      expect.stringContaining("reviewTab=activity"),
    );
    expect(screen.getByTestId("run-detail-assessment-correction-export-link")).toHaveAttribute(
      "href",
      expect.stringContaining("assessmentCorrectionExport=1"),
    );
  });

  it("defaults assessment pin to run id and manifest hash on legacy deliverables layout (FND-110 3d)", () => {
    const descriptorSha256 = "b".repeat(64);
    const runId = "22222222-2222-2222-2222-222222222222";
    const dispatchSpy = vi.spyOn(window, "dispatchEvent");

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId={runId}
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={{ ...manifestSummary, manifestHash: descriptorSha256 }}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByTestId("run-detail-assessment-correction-export-affordance")).toBeInTheDocument();
    fireEvent.click(screen.getByTestId("run-detail-assessment-correction-export-trigger"));

    expect(dispatchSpy).toHaveBeenCalled();
    const event = dispatchSpy.mock.calls[0]?.[0];
    expect(event).toBeInstanceOf(Event);
    expect((event as Event).type).toBe("archlucid:assessment-correction-status-download-request");

    dispatchSpy.mockRestore();
  });

  it("does not block deliverables when analysis coverage has no unresolved conflict", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-clear"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        analysisCoverage={{
          reasonCodes: [],
          evidenceArtifactId: "snap-1",
          state: "complete",
        }}
      />,
    );

    expect(screen.queryByTestId("run-detail-review-export-blocked-reason")).not.toBeInTheDocument();
    expect(goldenManifestProps.lastExportBlockedReason).toBeNull();
  });

  it("renders terraform advisory export on legacy deliverables layout", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-legacy-terraform"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
      />,
    );

    expect(screen.getByTestId("terraform-advisory-export-stub")).toBeInTheDocument();
  });

  it("blocks deliverables export when analysis coverage reports unresolved evidence conflict", () => {
    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable={false}
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        analysisCoverage={{
          reasonCodes: ["unresolved_evidence_conflict"],
          evidenceArtifactId: "snap-1",
        }}
      />,
    );

    const blockedReason = /unresolved evidence conflict must be adjudicated before deliverables export/i;
    expect(screen.getByTestId("run-detail-docx-export-blocked-reason")).toHaveTextContent(blockedReason);
    expect(screen.getByTestId("run-detail-review-export-blocked-reason")).toHaveTextContent(blockedReason);
    expect(screen.getByTestId("run-detail-bundle-export-blocked-reason")).toHaveTextContent(blockedReason);
    expect(goldenManifestProps.lastExportBlockedReason).toMatch(blockedReason);
    expect(screen.getByTestId("consulting-docx-export-stub")).toHaveAttribute(
      "data-deliverables-blocked",
      expect.stringMatching(/unresolved evidence conflict/i),
    );
    expect(screen.getByTestId("whitelabel-consulting-export-stub")).toHaveAttribute(
      "data-deliverables-blocked",
      expect.stringMatching(/unresolved evidence conflict/i),
    );
    expect(screen.getByTestId("terraform-advisory-export-stub")).toHaveAttribute(
      "data-deliverables-blocked",
      expect.stringMatching(/unresolved evidence conflict/i),
    );

    expect(screen.getByRole("button", { name: "Download review export (ZIP)" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Download architecture review report (DOCX)" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Download bundle (ZIP)" })).toBeDisabled();
  });

  it("blocks buyer-polished evidence bundle when unresolved evidence conflict is present", () => {
    searchParamsMock.mockReturnValue(new URLSearchParams("runDeliverablesOpen=1"));

    render(
      <RunDetailArtifactsExportsSection
        manifestId="manifest-1"
        runId="run-1"
        buyerPolishedArtifactTable
        artifacts={[]}
        artifactsFailure={null}
        artifactsMalformed={null}
        goldenManifestJsonForExport={null}
        manifestSummaryForUi={manifestSummary}
        manifestSummary={manifestSummary}
        trustEvidenceCard={null}
        analysisCoverage={{
          reasonCodes: ["unresolved_evidence_conflict"],
          evidenceArtifactId: "snap-1",
        }}
      />,
    );

    const blockedReason = /unresolved evidence conflict must be adjudicated before deliverables export/i;
    expect(screen.getByTestId("run-detail-evidence-bundle-export-blocked-reason")).toHaveTextContent(blockedReason);
    expect(screen.getByRole("button", { name: "Download evidence bundle" })).toBeDisabled();
  });
});
