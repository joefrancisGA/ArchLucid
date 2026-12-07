import { fireEvent, render, screen } from "@testing-library/react";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it, vi } from "vitest";

import { InventoryHiddenFilterHonestyBand } from "@/components/usability/InventoryHiddenFilterHonestyBand";
import { PersistentTrialStatusStrip } from "@/components/usability/PersistentTrialStatusStrip";
import { QuickReviewProofScopeField } from "@/components/usability/QuickReviewProofScopeField";
import { ReviewPackageEvidenceDensityStrip } from "@/components/usability/ReviewPackageEvidenceDensityStrip";
import { RunsListCompareSelectionBar } from "@/components/usability/RunsListCompareSelectionBar";
import { SimulatorModeAiOperationNotice } from "@/components/usability/SimulatorModeAiOperationNotice";
import { SimulatorRunRehearsalCaption } from "@/components/usability/SimulatorRunRehearsalCaption";
import { architectureReviewTemplates } from "@/data/review-templates";
import { BUYER_CTO_DEMO_TOUR_COLLAPSED_STORAGE_KEY } from "@/lib/buyer/buyer-cto-demo-tour-storage-keys";

const simulatorModeState = vi.hoisted(() => ({ isSimulator: true }));

vi.mock("@/hooks/use-agent-execution-mode", () => ({
  useAgentExecutionMode: () => ({
    mode: simulatorModeState.isSimulator ? "Simulator" : "Real",
    isSimulator: simulatorModeState.isSimulator,
    isLoading: false,
  }),
}));

const trialPathState = vi.hoisted(() => ({ pathname: "/architecture/reviews" }));

vi.mock("next/navigation", () => ({
  usePathname: () => trialPathState.pathname,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: false, mode: "guided", mounted: true }),
}));

vi.mock("@/components/shell/OperatorShellStatusQueryGate", () => ({
  useOperatorShellStatusConcernFetchEnabled: () => true,
}));

vi.mock("@/hooks/use-tenant-trial-status-query", () => ({
  useTenantTrialStatusQuery: () => ({
    data: {
      status: "Active",
      daysRemaining: 3,
      trialRunsUsed: 0,
      identityHandoffPending: false,
      trialSampleRunId: null,
    },
  }),
}));

vi.mock("@/lib/demo-ui-env", () => ({
  isBuyerPolishedOperatorShellEnv: () => false,
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" as const }),
}));

describe("ASPECTS-FE-D-47455-inventory-hidden-filter-status-with-action", () => {
  it("keeps role=status off the action toolbar wrapper", () => {
    render(
      <InventoryHiddenFilterHonestyBand
        honesty={{ hasHidden: true, hiddenCount: 2, line: "2 reviews hidden by filters" }}
        onShowAll={vi.fn()}
      />,
    );

    const band = screen.getByTestId("inventory-hidden-filter-honesty-band");

    expect(band).toHaveAttribute("role", "region");
    expect(band.getAttribute("role")).not.toBe("status");
    expect(band.querySelector('[role="status"]')).not.toBeNull();
    expect(screen.getByTestId("inventory-hidden-filter-show-all")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47466-trial-strip-suppressed-final-week", () => {
  it("still renders during the final week of an active trial", () => {
    trialPathState.pathname = "/architecture/reviews";
    render(<PersistentTrialStatusStrip />);

    expect(screen.getByTestId("persistent-trial-status-strip")).toBeInTheDocument();
    expect(screen.getByText(/3 days left on trial/i)).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47471-proof-scope-orphan-label-for", () => {
  it("does not ship a dangling htmlFor label without a target control", () => {
    const source = readFileSync(join(__dirname, "usability/QuickReviewProofScopeField.tsx"), "utf8");

    expect(source).not.toContain("quick-review-proof-scope-hidden");
    expect(source).not.toMatch(/htmlFor=/);

    render(<QuickReviewProofScopeField selected={["cost"]} onChange={vi.fn()} />);

    expect(screen.getByRole("group", { name: "Proof scope" })).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47475-evidence-density-status-with-link", () => {
  it("uses region semantics when an audit trail link is present", () => {
    render(
      <ReviewPackageEvidenceDensityStrip
        findingCount={1}
        evidenceArtifactCount={2}
        policiesCheckedLabel={null}
        governanceApprovalLabel={null}
        auditTrailHref="/governance/audit?runId=run-1"
      />,
    );

    const strip = screen.getByTestId("review-package-evidence-density-strip");

    expect(strip).toHaveAttribute("role", "region");
    expect(strip.getAttribute("role")).not.toBe("status");
    expect(screen.getByRole("link", { name: /view audit trail/i })).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47479-compare-selection-status-with-actions", () => {
  it("uses toolbar semantics around compare actions", () => {
    render(
      <RunsListCompareSelectionBar selectedRunIds={["run-a", "run-b"]} onClear={vi.fn()} />,
    );

    const bar = screen.getByTestId("runs-list-compare-selection-bar");

    expect(bar).toHaveAttribute("role", "toolbar");
    expect(bar.getAttribute("role")).not.toBe("status");
  });
});

describe("ASPECTS-FE-D-47483-simulator-ai-notice-status-not-alert", () => {
  it("announces simulator AI warnings as alerts", () => {
    simulatorModeState.isSimulator = true;
    render(<SimulatorModeAiOperationNotice />);

    expect(screen.getByTestId("simulator-mode-ai-operation-notice")).toHaveAttribute("role", "alert");
  });
});

describe("ASPECTS-FE-D-47485-rehearsal-caption-status-not-alert", () => {
  it("announces rehearsal captions as alerts", () => {
    simulatorModeState.isSimulator = true;
    render(<SimulatorRunRehearsalCaption />);

    expect(screen.getByTestId("simulator-run-rehearsal-caption")).toHaveAttribute("role", "alert");
  });
});

describe("ASPECTS-FE-D-47492-cto-demo-collapsed-setter-skips-storage", () => {
  it("persists collapsed toggles through the exported controller setter", () => {
    const source = readFileSync(join(__dirname, "use-buyer-cto-demo-tour-controller.ts"), "utf8");

    expect(source).toContain("setCollapsedPersisted");
    expect(source).toMatch(/writeBuyerCtoDemoTourCollapsed\(next\)/);
    expect(source).toContain("setCollapsed: setCollapsedPersisted");
    expect(BUYER_CTO_DEMO_TOUR_COLLAPSED_STORAGE_KEY.length).toBeGreaterThan(0);
  });
});

describe("ASPECTS-FE-D-47503-wizard-help-open-url-sync", () => {
  it("resyncs open state when wizardHelpOpen changes", () => {
    const source = readFileSync(
      join(__dirname, "wizard/ArchitectureRequestWizardHelpDrawer.tsx"),
      "utf8",
    );

    expect(source).toMatch(/useEffect\([\s\S]*wizardHelpOpenParam/);
    expect(source).toContain("parseArchitectureRequestWizardHelpOpenFromSearch(wizardHelpOpenParam)");
  });
});

describe("ASPECTS-FE-D-47535-working-guided-teaching-host-unmounted", () => {
  it("mounts WorkspaceModeGraduationOfferHost from the operator app shell", () => {
    const source = readFileSync(join(__dirname, "shell/AppShellMainAffordances.tsx"), "utf8");

    expect(source).toContain("WorkspaceModeGraduationOfferHost");
  });
});

describe("ASPECTS-FE-D-47539-hipaa-template-brief-typo", () => {
  it("fixes the corrupted HIPAA template brief wording", () => {
    const template = architectureReviewTemplates.find((entry) => entry.id === "compliance-gap-analysis-hipaa");

    expect(template).toBeDefined();
    expect(template!.briefText).toContain("patient identity");
    expect(template!.briefText).not.toMatch(/identit\s*—\s*his/i);
  });
});