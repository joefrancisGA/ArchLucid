import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  IMPACT_PREVIEW_EMPTY_NO_BASELINE_BODY,
  IMPACT_PREVIEW_EMPTY_NO_BASELINE_TITLE,
  IMPACT_PREVIEW_EMPTY_NO_CANDIDATES_TITLE,
  IMPACT_PREVIEW_BASELINE_LOAD_RETRY_LABEL,
  IMPACT_PREVIEW_LIST_LOAD_RETRY_LABEL,
  IMPACT_PREVIEW_ORIENTATION,
  IMPACT_PREVIEW_PAGE_TITLE,
  IMPACT_PREVIEW_SCOPE_WHAT_IT_IS,
  IMPACT_PREVIEW_TRUST_NOTICE,
} from "@/lib/impact-preview-page-copy";
import { DEFAULT_IMPACT_PREVIEW_COMPARISON_SCOPE } from "@/lib/impact-preview-page-types";

const baselineAvailabilityMock = vi.fn(() => ({
  loading: false,
  finalizedCount: 2,
  loadFailure: null,
  retry: vi.fn(),
}));

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: () => true,
}));

vi.mock("./use-impact-preview-baseline-availability", () => ({
  useImpactPreviewBaselineAvailability: () => baselineAvailabilityMock(),
}));

vi.mock("./use-is-operator-nav-href-reachable", () => ({
  useIsOperatorNavHrefReachable: () => true,
}));

vi.mock("./ImpactPreviewNextReviewFooterClient", () => ({
  ImpactPreviewNextReviewFooterClient: () => <div data-testid="impact-preview-next-review-footer-client" />,
}));

import { EvolutionReviewPageView } from "./EvolutionReviewPageView";
import type { EvolutionReviewPageViewModel } from "./evolution-review-view-model";

const onPickReviewForSimulating = vi.fn();

const defaultScopedViewProps = {
  scopedRunId: "run-1",
  scopedRunFilterActive: true,
  onPickReviewForSimulating,
};

function buildModel(overrides: Partial<EvolutionReviewPageViewModel> = {}): EvolutionReviewPageViewModel {
  return {
    isDemo: false,
    candidates: [],
    selectedId: null,
    setSelectedId: vi.fn(),
    selectedBaselineId: null,
    setSelectedBaselineId: vi.fn(),
    baselineOptions: [],
    comparisonScope: DEFAULT_IMPACT_PREVIEW_COMPARISON_SCOPE,
    toggleComparisonScope: vi.fn(),
    detail: null,
    listLoading: false,
    detailLoading: false,
    simulateBusy: false,
    listFailure: null,
    detailFailure: null,
    simulateFailure: null,
    loadList: vi.fn(),
    loadDetail: vi.fn(),
    onSimulate: vi.fn(),
    planSnapshot: null,
    lastRefreshedAt: null,
    continueLastPair: null,
    resumeContinueLastPair: vi.fn(),
    rememberBaselinePair: vi.fn(),
    ...overrides,
  };
}

describe("EvolutionReviewPageView", () => {
  it("renders the refined header and output preview when no simulation exists", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 2,
      loadFailure: null,
      retry: vi.fn(),
    });

    render(
      <EvolutionReviewPageView
        {...defaultScopedViewProps}
        model={buildModel({
          candidates: [
            {
              candidateChangeSetId: "candidate-1",
              sourcePlanId: "plan-1",
              status: "Ready",
              title: "Retire legacy integration",
              summary: "Consolidate ingress paths.",
              derivationRuleVersion: "v1",
              createdUtc: "2026-07-01T12:00:00Z",
            },
          ],
          selectedId: "candidate-1",
          baselineOptions: [{ runId: "run-1", label: "Claims intake baseline" }],
          selectedBaselineId: "run-1",
        })}
      />,
    );

    expect(screen.getByRole("heading", { name: IMPACT_PREVIEW_PAGE_TITLE, level: 2 })).toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-refresh-button")).toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-setup-card")).toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-output-preview")).toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-simulate-button")).toBeInTheDocument();
    expect(screen.getByText(IMPACT_PREVIEW_ORIENTATION)).toBeInTheDocument();
    expect(screen.queryByText(/DevelopmentBypass/i)).not.toBeInTheDocument();
  });

  it("only shows simulation results for the selected baseline", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 2,
      loadFailure: null,
      retry: vi.fn(),
    });
    const candidate = {
      candidateChangeSetId: "candidate-1",
      sourcePlanId: "plan-1",
      status: "Ready",
      title: "Retire legacy integration",
      summary: "Consolidate ingress paths.",
      derivationRuleVersion: "v1",
      createdUtc: "2026-07-01T12:00:00Z",
    };
    const model = buildModel({
      candidates: [candidate],
      selectedId: candidate.candidateChangeSetId,
      baselineOptions: [
        { runId: "run-1", label: "First baseline" },
        { runId: "run-2", label: "Second baseline" },
      ],
      selectedBaselineId: "run-1",
      detail: {
        candidate,
        planSnapshotJson: "{}",
        simulationRuns: [
          {
            simulationRunId: "simulation-1",
            baselineArchitectureRunId: "run-1",
            evaluationMode: "Shadow",
            outcomeJson: "{}",
            isShadowOnly: true,
          },
        ],
      },
    });

    const { rerender } = render(<EvolutionReviewPageView {...defaultScopedViewProps} model={model} />);
    expect(screen.getByTestId("impact-preview-results-section")).toBeInTheDocument();

    rerender(
      <EvolutionReviewPageView {...defaultScopedViewProps} model={{ ...model, selectedBaselineId: "run-2" }} />,
    );

    expect(screen.queryByTestId("impact-preview-results-section")).not.toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-output-preview")).toBeInTheDocument();
  });

  it("shows the no proposed changes empty state", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 2,
      loadFailure: null,
      retry: vi.fn(),
    });

    render(
      <EvolutionReviewPageView
        scopedRunId=""
        scopedRunFilterActive={false}
        onPickReviewForSimulating={onPickReviewForSimulating}
        model={buildModel()}
      />,
    );

    expect(screen.getByTestId("impact-preview-no-candidates-empty-state")).toBeInTheDocument();
    expect(screen.getByText(IMPACT_PREVIEW_EMPTY_NO_CANDIDATES_TITLE)).toBeInTheDocument();
    expect(screen.queryByTestId("impact-preview-setup-card")).not.toBeInTheDocument();
  });

  it("shows the no baseline blocked state without selector or policy-consistency copy", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 0,
      loadFailure: null,
      retry: vi.fn(),
    });

    render(
      <EvolutionReviewPageView
        scopedRunId=""
        scopedRunFilterActive={false}
        onPickReviewForSimulating={onPickReviewForSimulating}
        model={buildModel()}
      />,
    );

    expect(screen.getByTestId("impact-preview-no-baseline-empty-state")).toBeInTheDocument();
    expect(screen.getByText(IMPACT_PREVIEW_EMPTY_NO_BASELINE_TITLE)).toBeInTheDocument();
    expect(screen.getByText(IMPACT_PREVIEW_EMPTY_NO_BASELINE_BODY)).toBeInTheDocument();
    expect(screen.getByLabelText("Status: Action needed")).toBeInTheDocument();
    expect(screen.queryByText(IMPACT_PREVIEW_ORIENTATION)).not.toBeInTheDocument();
    expect(screen.queryByText(IMPACT_PREVIEW_TRUST_NOTICE)).not.toBeInTheDocument();
    expect(screen.queryByText(IMPACT_PREVIEW_SCOPE_WHAT_IT_IS)).not.toBeInTheDocument();
    expect(screen.queryByTestId("impact-preview-setup-card")).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-capability-boundary")).not.toBeInTheDocument();
  });

  it("offers retry when baseline discovery fails", () => {
    const retry = vi.fn();
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 0,
      loadFailure: {
        message: "Could not load baseline reviews.",
        problem: null,
        correlationId: null,
        httpStatus: 503,
        retryAfterSeconds: null,
      },
      retry,
    });

    render(
      <EvolutionReviewPageView
        scopedRunId=""
        scopedRunFilterActive={false}
        onPickReviewForSimulating={onPickReviewForSimulating}
        model={buildModel()}
      />,
    );

    expect(screen.getByTestId("impact-preview-baseline-load-failure")).toBeInTheDocument();
    expect(screen.queryByTestId("impact-preview-no-baseline-empty-state")).not.toBeInTheDocument();
    fireEvent.click(screen.getByTestId("impact-preview-baseline-load-retry"));
    expect(retry).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("button", { name: IMPACT_PREVIEW_BASELINE_LOAD_RETRY_LABEL })).toBeInTheDocument();
  });

  it("offers retry when proposed changes fail to load", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 2,
      loadFailure: null,
      retry: vi.fn(),
    });
    const loadList = vi.fn();

    render(
      <EvolutionReviewPageView
        {...defaultScopedViewProps}
        model={buildModel({
          listFailure: {
            message: "Could not load proposed changes.",
            problem: null,
            correlationId: null,
            httpStatus: 503,
            retryAfterSeconds: null,
          },
          loadList,
        })}
      />,
    );

    expect(screen.getByTestId("impact-preview-list-load-failure")).toBeInTheDocument();
    fireEvent.click(screen.getByTestId("impact-preview-list-load-retry"));

    expect(loadList).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("button", { name: IMPACT_PREVIEW_LIST_LOAD_RETRY_LABEL })).toBeInTheDocument();
  });

  it("shows continue last baseline pair when stored pair differs from the current selection", () => {
    baselineAvailabilityMock.mockReturnValue({
      loading: false,
      finalizedCount: 2,
      loadFailure: null,
      retry: vi.fn(),
    });
    const resumeContinueLastPair = vi.fn();

    render(
      <EvolutionReviewPageView
        scopedRunId=""
        scopedRunFilterActive={false}
        onPickReviewForSimulating={onPickReviewForSimulating}
        model={buildModel({
          continueLastPair: { baselineRunId: "run-prior", candidateRunId: "candidate-prior" },
          resumeContinueLastPair,
        })}
      />,
    );

    expect(screen.getByTestId("impact-preview-continue-last-baseline-pair-row")).toBeInTheDocument();
    fireEvent.click(screen.getByTestId("impact-preview-continue-last-baseline-pair-open"));
    expect(resumeContinueLastPair).toHaveBeenCalledWith({
      baselineRunId: "run-prior",
      candidateRunId: "candidate-prior",
    });
  });
});
