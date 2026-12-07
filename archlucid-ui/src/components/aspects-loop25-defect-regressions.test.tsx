import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { renderHook } from "@testing-library/react";
import { createElement, useSyncExternalStore, type ReactElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ProvenanceGraphViewport } from "@/components/provenance/ProvenanceGraphViewport";
import { ProvenanceGraphViewportControls } from "@/components/provenance/ProvenanceGraphViewportChrome";
import { ProvenanceNextReviewFooter } from "@/components/provenance/ProvenanceNextReviewFooter";
import { ProvenanceSectionNav } from "@/components/provenance/ProvenanceSectionNav";
import { ReplayValidationImpactSummary } from "@/components/replay/ReplayValidationImpactSummary";
import { FavoriteReviewsList } from "@/components/reviews/FavoriteReviewsList";
import { FinalizeReadinessStrip } from "@/components/reviews/FinalizeReadinessStrip";
import { ReviewFailureTechnicalMetadataDisclosure } from "@/components/reviews/ReviewFailureTechnicalMetadataDisclosure";
import { ReviewShareCollaboratorStrip } from "@/components/reviews/ReviewShareCollaboratorStrip";
import { RunDetailCareerArtifactHonestyStrip } from "@/components/reviews/RunDetailCareerArtifactHonestyStrip";
import { RunDetailPreFinalizeGateHonestyStrip } from "@/components/reviews/RunDetailPreFinalizeGateHonestyStrip";
import { useReviewDetailWorkspaceRoomElicitation } from "@/components/reviews/use-review-detail-workspace-room-elicitation";
import { RunInspectorPreview } from "@/components/runs/RunInspectorPreview";
import { RunTableRowErrorBoundary } from "@/components/runs/RunTableRowErrorBoundary";
import { writeFavoriteReviews } from "@/lib/favorite-reviews";
import { REVIEW_FAILURE_TECHNICAL_METADATA_OPEN_PARAM } from "@/lib/reviews/review-failure-technical-metadata-disclosure-url";
import { REVIEW_ROOM_ELICITATION_PARAM } from "@/lib/reviews/review-room-elicitation-url";
import {
  RUN_INSPECTOR_MORE_OPEN_PARAM,
  RUN_INSPECTOR_TECH_OPEN_PARAM,
} from "@/lib/runs/run-inspector-preview-panels-url";
import type { RunSummary } from "@/types/authority";

const navigationMock = vi.hoisted(() => ({
  pathname: "/architecture/reviews",
  search: "",
  replace: vi.fn(),
}));

const loop25SearchHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "" };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyQuery(query: string): void {
      state.query = query;

      for (const listener of listeners) {
        listener();
      }
    },
    reset(): void {
      state.query = "";
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => navigationMock.pathname,
  useRouter: () => ({ replace: navigationMock.replace }),
  useSearchParams: () => new URLSearchParams(loop25SearchHarness.state.query),
}));

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    ...rest
  }: {
    href: string;
    children: ReactNode;
    [key: string]: unknown;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

function SearchParamsHost({ children }: { readonly children: ReactNode }): React.JSX.Element {
  useSyncExternalStore(
    loop25SearchHarness.subscribe,
    () => loop25SearchHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: true }),
}));

const healthReadyMock = vi.hoisted(() =>
  vi.fn(() => ({
    data: {
      preCommitGateEnabled: true,
      status: "Healthy",
      entries: [],
      agentOutputQualityGateMode: "PilotStrict",
      pilotStrictHoldOnUnsupportedSemanticSupport: true,
    },
  })),
);

vi.mock("@/hooks/use-effective-working-career-rehearsal-door", () => ({
  useEffectiveWorkingCareerRehearsalDoor: () => ({
    door: "career",
    effectiveDoor: "career",
    mounted: true,
  }),
}));

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: () => healthReadyMock(),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => false,
  useProductionDeskChrome: () => true,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => false,
    isBuyerSafeDemoMarketingChromeEnv: () => false,
    isNextPublicDemoMode: () => false,
  };
});

vi.mock("@/lib/buyer/buyer-safe-review-navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/buyer/buyer-safe-review-navigation")>();

  return {
    ...actual,
    isBuyerSafePrimaryReviewNavigationPreferred: () => false,
  };
});

function minimalRunSummary(): RunSummary {
  return {
    runId: "run-loop25",
    projectId: "default",
    description: "Loop 25 preview",
    createdUtc: "2026-12-07T12:00:00.000Z",
    hasFindingsSnapshot: false,
    hasGoldenManifest: false,
    hasArtifactBundle: false,
    hasGraphSnapshot: false,
    hasContextSnapshot: false,
  };
}

function ThrowOnRender(): ReactElement {
  throw new Error("render failure");
}

beforeEach(() => {
  loop25SearchHarness.reset();
  navigationMock.pathname = "/architecture/reviews";
  navigationMock.search = "";
  navigationMock.replace.mockClear();
  window.localStorage.clear();
  window.history.replaceState({}, "", "/architecture/reviews");
});

describe("ASPECTS-FE-D-46976-graph-empty-duplicate-testid", () => {
  it("uses distinct test ids for unrecorded linkage vs filter-empty states", () => {
    const { rerender } = render(
      <ProvenanceGraphViewport
        nodes={[]}
        edges={[]}
        selectedNodeId={null}
        highlightedEdgeId={null}
        activeFilters={new Set()}
        layoutSeed={0}
        onSelectNode={vi.fn()}
        onHighlightEdge={vi.fn()}
      />,
    );

    expect(screen.getByTestId("provenance-graph-empty-no-linkage")).toBeInTheDocument();

    rerender(
      <ProvenanceGraphViewport
        nodes={[{ id: "n1", type: "Finding", referenceId: "f-1", name: "Risk" }]}
        edges={[]}
        selectedNodeId={null}
        highlightedEdgeId={null}
        activeFilters={new Set(["ContextSnapshot"])}
        layoutSeed={0}
        onSelectNode={vi.fn()}
        onHighlightEdge={vi.fn()}
      />,
    );

    expect(screen.getByTestId("provenance-graph-empty-filtered")).toBeInTheDocument();
    expect(screen.queryByTestId("provenance-graph-empty-no-linkage")).not.toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46978-zoom-control-aria-label-scroll-hint", () => {
  it("labels click zoom controls without Ctrl+scroll hints", () => {
    render(
      <ProvenanceGraphViewportControls
        expanded={false}
        onExpandedChange={vi.fn()}
        onZoomBy={vi.fn()}
        onFitToView={vi.fn()}
        onResetLayout={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", { name: "Zoom in" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Zoom out" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Ctrl \+ scroll/i })).not.toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46979-next-review-body-aria-label", () => {
  it("keeps the continue-with sentence as the accessible subtitle", () => {
    render(
      <ProvenanceNextReviewFooter
        target={{
          runId: "run-next",
          reviewTitle: "Payments modernization",
          href: "/architecture/reviews/run-next/provenance",
        }}
      />,
    );

    expect(screen.getByText(/Continue with/)).toHaveTextContent("Payments modernization");
    expect(screen.getByText(/Continue with/).getAttribute("aria-label")).toBeNull();
  });
});

describe("ASPECTS-FE-D-46983-section-nav-mobile-missing-aria-controls", () => {
  it("wires aria-controls on the mobile On-this-page toggle", () => {
    loop25SearchHarness.state.query = "provNavOpen=1";

    render(
      <ProvenanceSectionNav
        placement="inline-top"
        sections={[
          { id: "prov-a", label: "Graph" },
          { id: "prov-b", label: "Timeline" },
          { id: "prov-c", label: "Tables" },
        ]}
      />,
    );

    const toggle = screen.getByRole("button", { name: /On this page/i });

    expect(toggle).toHaveAttribute("aria-controls", "provenance-section-nav-mobile-panel");
    expect(document.getElementById("provenance-section-nav-mobile-panel")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46993-impact-summary-section-labelling", () => {
  it("matches the visible Selected operation heading in aria-label", () => {
    render(<ReplayValidationImpactSummary mode="ReconstructOnly" />);

    expect(screen.getByRole("region", { name: "Selected operation" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Selected operation" })).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47011-favorite-reviews-section-labelling", () => {
  it("references the visible heading with aria-labelledby", async () => {
    writeFavoriteReviews([
      { runId: "run-pin", title: "Pinned package", pinnedAt: "2026-12-07T12:00:00.000Z" },
    ]);

    render(<FavoriteReviewsList />);

    await waitFor(() => {
      expect(screen.getByTestId("favorite-reviews-list")).toBeInTheDocument();
    });

    const section = screen.getByTestId("favorite-reviews-list");
    const heading = screen.getByRole("heading", { name: "Pinned reviews" });

    expect(section).toHaveAttribute("aria-labelledby", heading.id);
    expect(section.getAttribute("aria-label")).toBeNull();
  });
});

describe("ASPECTS-FE-D-47014-finalize-blocked-status-role", () => {
  it("uses role=alert for commit-blocking finalize strip", () => {
    render(<FinalizeReadinessStrip commitBlockedReason="Execution failed — re-run the review before finalizing." />);

    expect(screen.getByTestId("finalize-readiness-strip")).toHaveAttribute("role", "alert");
  });
});

describe("ASPECTS-FE-D-47021-failure-metadata-disclosure-url-init", () => {
  const failureProps = {
    runId: "run-abc",
    lastFailureSummary: {
      failureClass: "invalidOperation",
      reasonCode: "NoScheduledAgentTasks",
    },
  };

  it("initializes open state from the reviewFailureTechnicalMetadataOpen search param", () => {
    loop25SearchHarness.state.query = `${REVIEW_FAILURE_TECHNICAL_METADATA_OPEN_PARAM}=1`;

    render(
      <SearchParamsHost>
        <ReviewFailureTechnicalMetadataDisclosure {...failureProps} />
      </SearchParamsHost>,
    );

    expect(screen.getByTestId("review-package-failure-technical-metadata")).toHaveAttribute("open");
  });
});

describe("ASPECTS-FE-D-47031-invite-collaborator-ungated", () => {
  it("blocks invite navigation when canInviteReviewer is false", () => {
    render(<ReviewShareCollaboratorStrip runId="run-1" isCommitted={false} canInviteReviewer={false} />);

    const link = screen.getByTestId("review-invite-collaborator-link");

    expect(link).toHaveAttribute("aria-disabled", "true");
    expect(link).toHaveAttribute("tabindex", "-1");

    const event = new MouseEvent("click", { bubbles: true, cancelable: true });
    const prevented = !link.dispatchEvent(event);

    expect(prevented).toBe(true);
  });
});

describe("ASPECTS-FE-D-47036-career-blocked-status-role", () => {
  it("uses role=alert when career artifact blocked reasons are shown", () => {
    render(
      <RunDetailCareerArtifactHonestyStrip
        artifactKind="finalize"
        runId="run-1"
        progressSummary={null}
        manifestSummary={null}
        graphSnapshot={null}
        enginesSucceeded={35}
        transparencyTrail={null}
      />,
    );

    expect(screen.getByTestId("run-detail-career-artifact-honesty-strip")).toHaveAttribute("role", "alert");
  });
});

describe("ASPECTS-FE-D-47046-unsupported-hold-status-role", () => {
  it("uses role=alert on unsupported semantic-support finalize hold banner", () => {
    render(
      <RunDetailPreFinalizeGateHonestyStrip
        findings={[
          {
            findingId: "f-1",
            title: "Ingress path",
            severity: "Error",
            classification: "DecisionGradeFinding",
            semanticSupportBand: "Unsupported",
          },
        ]}
        manifestFinalized={false}
        structuralExecutionMode="Real"
      />,
    );

    expect(
      screen.getByTestId("run-detail-pre-finalize-unsupported-semantic-support-hold-strip"),
    ).toHaveAttribute("role", "alert");
  });
});

describe("ASPECTS-FE-D-47053-room-elicitation-url-hydration", () => {
  it("seeds room elicitation from useSearchParams when window.location.search lags", () => {
    loop25SearchHarness.state.query = `reviewTab=overview&${REVIEW_ROOM_ELICITATION_PARAM}=1`;
    window.history.replaceState({}, "", "/architecture/reviews/run-a?reviewTab=findings");

    const { result } = renderHook(() => useReviewDetailWorkspaceRoomElicitation(), {
      wrapper: SearchParamsHost,
    });

    expect(result.current.roomElicitationActive).toBe(true);
  });
});

describe("ASPECTS-FE-D-47071-run-inspector-panels-url-hydration", () => {
  it("seeds inspector panels from useSearchParams when window.location.search lags", () => {
    loop25SearchHarness.state.query = `${RUN_INSPECTOR_MORE_OPEN_PARAM}=1&${RUN_INSPECTOR_TECH_OPEN_PARAM}=1`;
    navigationMock.pathname = "/architecture/reviews";
    window.history.replaceState({}, "", "/architecture/reviews?status=active");

    render(
      <SearchParamsHost>
        <RunInspectorPreview run={minimalRunSummary()} />
      </SearchParamsHost>,
    );

    expect(screen.getByRole("button", { name: "▾ Less" })).toBeInTheDocument();
    expect(screen.getByText("Review ID")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47076-run-row-error-colspan-compare", () => {
  it("honors the compare-enabled column count on error rows", () => {
    const consoleError = vi.spyOn(console, "error").mockImplementation(() => {});

    render(
      <table>
        <tbody>
          <RunTableRowErrorBoundary runId="run-err" tableColumnCount={4}>
            <ThrowOnRender />
          </RunTableRowErrorBoundary>
        </tbody>
      </table>,
    );

    const cell = screen.getByTestId("runs-row-error-run-err").querySelector("td");

    expect(cell).toHaveAttribute("colspan", "4");

    consoleError.mockRestore();
  });
});