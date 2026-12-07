import { act, fireEvent, render, renderHook, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

let canMutate = true;
let delayPanelNavigation = false;
let recurrenceSearchParams = new URLSearchParams({ runId: "22222222-2222-2222-2222-222222222222" });
let workspaceActiveRunId = "22222222-2222-2222-2222-222222222222";

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: () => canMutate,
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: (): boolean => true,
  useProductionEvalChrome: (): boolean => false,
}));

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({
    activeRunId: workspaceActiveRunId,
    displayTitle: workspaceActiveRunId.length > 0 ? "Workspace review" : "",
  }),
}));

function applyRecurrenceSchedulesHrefToSearchParams(href: string): void {
  try {
    const url = new URL(href, "http://localhost");
    recurrenceSearchParams = new URLSearchParams(url.search);
  } catch {
    // Ignore malformed href strings in tests.
  }
}

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();

  return {
    ...actual,
    usePathname: () => "/governance/recurrence-schedules",
    useRouter: () => ({
      back: vi.fn(),
      forward: vi.fn(),
      prefetch: vi.fn(),
      push: vi.fn((href: string) => {
        applyRecurrenceSchedulesHrefToSearchParams(href);
      }),
      refresh: vi.fn(),
      replace: vi.fn((href: string) => {
        if (!delayPanelNavigation) {
          applyRecurrenceSchedulesHrefToSearchParams(href);
        }
      }),
    }),
    useSearchParams: () => recurrenceSearchParams,
  };
});

vi.mock("@/lib/api/governance-stickiness-api", () => ({
  createArchitectureReviewRecurrenceSchedule: vi.fn(),
  listArchitectureReviewRecurrenceSchedules: vi.fn(),
  updateArchitectureReviewRecurrenceSchedule: vi.fn(),
  previewRecurrenceScheduleRuns: vi.fn(),
}));

import * as governanceApi from "@/lib/api/governance-stickiness-api";
import RecurrenceSchedulesClient from "@/components/governance/RecurrenceSchedulesClient";
import { useRecurrenceSchedulesClient } from "./use-recurrence-schedules-client";
import { enterpriseMutationControlDisabledTitle } from "@/lib/enterprise-controls-context-copy";
import { GOVERNANCE_OVERVIEW_PAGE_LEAD } from "@/lib/governance/governance-overview-copy";
import {
  RECURRENCE_SCHEDULE_EXAMPLES,
  RECURRENCE_SCHEDULES_EMPTY_DESCRIPTION,
  RECURRENCE_SCHEDULES_EMPTY_SUPPORTING,
  RECURRENCE_SCHEDULES_HELPER_TITLE,
  RECURRENCE_SCHEDULES_HOW_IT_WORKS_BODY,
  RECURRENCE_SCHEDULES_PAGE_SUBTITLE,
  RECURRENCE_SCHEDULES_PENDING_APPROVALS_HREF,
  RECURRENCE_SCHEDULES_REVIEW_PACKAGES_HREF,
  RECURRENCE_SCHEDULES_RISK_REGISTER_HREF,
} from "@/lib/recurrence-schedules-copy";
import {
  RECURRENCE_SCHEDULES_FIRST_VIEWPORT_ID,
  RECURRENCE_SCHEDULES_SKIP_LINK_LABEL,
  RECURRENCE_SCHEDULES_SKIP_TARGET_ID,
} from "@/lib/recurrence-schedules-page-copy";
import { RECURRENCE_SCHEDULES_CLAIM_DISCIPLINE } from "@/lib/recurrence-schedules-evidence-copy";

const sampleSchedule = {
  scheduleId: "11111111-1111-1111-1111-111111111111",
  sourceRunId: "22222222-2222-2222-2222-222222222222",
  name: "Weekly architecture review",
  cronExpression: "0 8 * * 1",
  nextRunUtc: "2026-06-23T08:00:00.000Z",
  lastTriggeredUtc: "2026-06-16T08:00:00.000Z",
  isEnabled: true,
  lastRunStatus: "succeeded",
  consecutiveFailureCount: 0,
  lastErrorMessage: null,
};

describe("RecurrenceSchedulesClient", () => {
  beforeEach(() => {
    canMutate = true;
    delayPanelNavigation = false;
    recurrenceSearchParams = new URLSearchParams({ runId: "22222222-2222-2222-2222-222222222222" });
    workspaceActiveRunId = "22222222-2222-2222-2222-222222222222";
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([]);
    vi.mocked(governanceApi.updateArchitectureReviewRecurrenceSchedule).mockResolvedValue(sampleSchedule);
    vi.mocked(governanceApi.previewRecurrenceScheduleRuns).mockResolvedValue({
      isValid: true,
      nextRunUtc: ["2026-06-23T08:00:00.000Z"],
    });
  });

  it("orients with OperatorPageHeader subtitle — not governance overview LayerHeader (TB-1129)", async () => {
    render(<RecurrenceSchedulesClient />);

    expect(await screen.findByTestId("recurrence-schedules-page")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: RECURRENCE_SCHEDULES_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${RECURRENCE_SCHEDULES_SKIP_TARGET_ID}`,
    );
    expect(screen.getByTestId(RECURRENCE_SCHEDULES_FIRST_VIEWPORT_ID)).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Recurrence schedules" })).toBeInTheDocument();
    expect(screen.getByText(RECURRENCE_SCHEDULES_PAGE_SUBTITLE)).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedules-claim-discipline")).toHaveTextContent(
      RECURRENCE_SCHEDULES_CLAIM_DISCIPLINE,
    );
    expect(screen.queryByText(GOVERNANCE_OVERVIEW_PAGE_LEAD)).not.toBeInTheDocument();
    expect(screen.queryByText(/Workspace approval status, pending approvals/i)).not.toBeInTheDocument();
  });

  it("keeps one short lead and folds longer prose into How-it-works (TB-1130)", async () => {
    render(<RecurrenceSchedulesClient />);

    expect(await screen.findByTestId("recurrence-schedules-page")).toBeInTheDocument();
    expect(screen.getByText(RECURRENCE_SCHEDULES_PAGE_SUBTITLE)).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedules-create-action")).toBeInTheDocument();

    const emptyState = await screen.findByTestId("recurrence-schedules-empty-state");
    const howItWorks = screen.getByTestId("recurrence-schedules-how-it-works");

    expect(
      emptyState.compareDocumentPosition(howItWorks) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();

    expect(howItWorks).toBeInTheDocument();
    expect(howItWorks).not.toHaveAttribute("open");
    expect(screen.getByText(RECURRENCE_SCHEDULES_HOW_IT_WORKS_BODY)).toBeInTheDocument();

    expect(emptyState).toHaveTextContent(RECURRENCE_SCHEDULES_EMPTY_DESCRIPTION);
    // Supporting sentence is folded into How-it-works — not repeated in the empty card.
    expect(emptyState).not.toHaveTextContent(RECURRENCE_SCHEDULES_EMPTY_SUPPORTING);
  });

  it("renders helpful empty state copy and create action", async () => {
    render(<RecurrenceSchedulesClient />);

    const emptyState = await screen.findByTestId("recurrence-schedules-empty-state");

    expect(emptyState).toBeInTheDocument();
    expect(screen.getByText("No recurrence schedules yet")).toBeInTheDocument();
    expect(emptyState).toHaveTextContent(RECURRENCE_SCHEDULES_EMPTY_DESCRIPTION);
    expect(emptyState).not.toHaveTextContent(RECURRENCE_SCHEDULES_EMPTY_SUPPORTING);
    expect(screen.getByTestId("recurrence-schedules-create-action")).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedule-examples")).toBeInTheDocument();
  });

  it("keeps one primary Create and one secondary link when empty (TB-1131 / TB-1133)", async () => {
    render(<RecurrenceSchedulesClient />);

    await screen.findByTestId("recurrence-schedules-empty-state");

    const createButtons = screen.getAllByRole("button", { name: "Create recurrence schedule" });

    expect(createButtons).toHaveLength(1);
    expect(createButtons[0]?.className).toContain("al-primary-action-bg");
    expect(screen.getByTestId("recurrence-schedules-create-action")).toBe(createButtons[0]);

    expect(screen.getAllByRole("link", { name: "View architecture reviews" })).toHaveLength(1);
    expect(screen.queryByRole("link", { name: "View pending approvals" })).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Open risk register" })).not.toBeInTheDocument();

    const secondaryNav = screen.getByTestId("recurrence-schedules-secondary-links");

    expect(secondaryNav).toContainElement(screen.getByRole("link", { name: "View architecture reviews" }));
    expect(secondaryNav.querySelector("button")).toBeNull();
  });

  it("hides the workflow helper disclosure when empty (TB-1133)", async () => {
    render(<RecurrenceSchedulesClient />);

    await screen.findByTestId("recurrence-schedules-empty-state");
    expect(screen.queryByTestId("recurrence-schedules-helper-card")).not.toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedules-page")).toHaveAttribute("data-empty-composition", "true");
  });

  it("demotes workflow helper to collapsed disclosure when schedules exist (TB-1573)", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByText("Weekly architecture review").length).toBeGreaterThan(0);
    });

    const helper = screen.getByTestId("recurrence-schedules-helper-card");
    expect(helper.tagName.toLowerCase()).toBe("details");
    expect(helper).not.toHaveAttribute("open");
    expect(helper).toHaveTextContent(RECURRENCE_SCHEDULES_HELPER_TITLE);
    expect(screen.getByTestId("recurrence-schedules-page")).toHaveAttribute("data-empty-composition", "false");
    // Single-column page root — helper is disclosure in the main stack, not a right-rail aside.
    expect(helper.closest("aside")).toBeNull();
    expect(screen.getByTestId("recurrence-schedules-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedules-continue-last-viewed-open")).toBeInTheDocument();
  });

  it("uses a compact examples chooser under Create when empty (TB-1133)", async () => {
    render(<RecurrenceSchedulesClient />);

    await screen.findByTestId("recurrence-schedules-empty-state");

    const examples = screen.getByTestId("recurrence-schedule-examples");

    expect(examples).toHaveAttribute("data-variant", "compact");
    expect(screen.getByText("Start from a common cadence")).toBeInTheDocument();
    expect(screen.getByText(RECURRENCE_SCHEDULE_EXAMPLES[0]!.whenToUse)).toBeInTheDocument();
  });

  it("links the empty secondary action to architecture reviews", async () => {
    render(<RecurrenceSchedulesClient />);

    await screen.findByTestId("recurrence-schedules-empty-state");

    expect(screen.getByRole("link", { name: "View architecture reviews" })).toHaveAttribute(
      "href",
      RECURRENCE_SCHEDULES_REVIEW_PACKAGES_HREF,
    );
  });

  it("restores full secondary links when schedules exist", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByText("Weekly architecture review").length).toBeGreaterThan(0);
    });

    expect(screen.getByRole("link", { name: "View architecture reviews" })).toHaveAttribute(
      "href",
      RECURRENCE_SCHEDULES_REVIEW_PACKAGES_HREF,
    );
    expect(screen.getByRole("link", { name: "View pending approvals" })).toHaveAttribute(
      "href",
      RECURRENCE_SCHEDULES_PENDING_APPROVALS_HREF,
    );
    expect(screen.getByRole("link", { name: "Open risk register" })).toHaveAttribute(
      "href",
      RECURRENCE_SCHEDULES_RISK_REGISTER_HREF,
    );
  });

  it("renders schedule rows when data exists", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByText("Weekly architecture review").length).toBeGreaterThan(0);
    });

    expect(screen.getByText("0 8 * * 1")).toBeInTheDocument();
    expect(screen.getByText("Last run OK")).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-enabled-11111111-1111-1111-1111-111111111111")).toBeInTheDocument();
    expect(screen.queryByTestId("recurrence-schedules-empty-state")).not.toBeInTheDocument();
  });

  it("shows paused status when schedule recurrence is stopped", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([
      { ...sampleSchedule, isEnabled: false, lastRunStatus: "never" },
    ]);

    render(<RecurrenceSchedulesClient />);

    expect(await screen.findByText("Paused")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Resume" })).toBeInTheDocument();
  });

  it("opens create panel from the sole primary Create action", async () => {
    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getByTestId("recurrence-schedules-create-action")).toBeInTheDocument();
    });
    fireEvent.click(screen.getByTestId("recurrence-schedules-create-action"));

    expect(screen.getByTestId("recurrence-schedule-create-panel")).toBeInTheDocument();
    expect(screen.queryByTestId("recurrence-schedules-create-action")).not.toBeInTheDocument();
  });

  it("applies example human cadence click into create panel cron (TB-1132)", async () => {
    const example = RECURRENCE_SCHEDULE_EXAMPLES[0]!;

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getByTestId(`recurrence-schedule-example-${example.cronExpression}`)).toBeInTheDocument();
    });
    fireEvent.click(screen.getByTestId(`recurrence-schedule-example-${example.cronExpression}`));

    expect(screen.getByTestId("recurrence-schedule-create-panel")).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedule-name")).toHaveValue(example.title);
    expect(screen.getByTestId("cron-expression-input")).toHaveValue(example.cronExpression);
    const humanLines = screen.getAllByTestId("recurrence-schedule-example-human-cadence");
    expect(humanLines[0]?.textContent).toContain(example.humanCadence);
  });

  it("moves Create to the header when schedules exist (TB-1131)", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByText("Weekly architecture review").length).toBeGreaterThan(0);
    });

    expect(screen.queryByTestId("recurrence-schedules-empty-state")).not.toBeInTheDocument();
    expect(screen.getAllByRole("button", { name: "Create recurrence schedule" })).toHaveLength(1);
    expect(screen.getByTestId("recurrence-schedules-create-action").className).toContain("al-primary-action-bg");
  });

  it("keeps an active schedule enabled when saving metadata changes", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByText("Weekly architecture review").length).toBeGreaterThan(0);
    });

    fireEvent.click(screen.getByTestId(`recurrence-more-${sampleSchedule.scheduleId}`));
    fireEvent.click(screen.getByRole("button", { name: "Edit" }));
    fireEvent.change(screen.getByTestId("recurrence-schedule-name"), {
      target: { value: "Updated weekly review" },
    });
    fireEvent.click(screen.getByTestId("recurrence-save-changes"));

    await waitFor(() => {
      expect(governanceApi.updateArchitectureReviewRecurrenceSchedule).toHaveBeenCalledWith(
        sampleSchedule.scheduleId,
        {
          name: "Updated weekly review",
          cronExpression: sampleSchedule.cronExpression,
          isEnabled: true,
        },
      );
    });
  });

  it("confirms before disabling an enabled recurrence schedule", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    fireEvent.click(await screen.findByTestId(`recurrence-toggle-${sampleSchedule.scheduleId}`));

    expect(await screen.findByRole("alertdialog")).toBeInTheDocument();
    expect(screen.getByText("Disable recurrence schedule?")).toBeInTheDocument();
    expect(governanceApi.updateArchitectureReviewRecurrenceSchedule).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Disable schedule" }));

    await waitFor(() => {
      expect(governanceApi.updateArchitectureReviewRecurrenceSchedule).toHaveBeenCalledWith(
        sampleSchedule.scheduleId,
        { isEnabled: false },
      );
    });
  });

  it("preserves an unsaved schedule draft when the router acknowledges the editor", async () => {
    delayPanelNavigation = true;
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);
    const { result, rerender } = renderHook(() => useRecurrenceSchedulesClient());
    await waitFor(() => expect(result.current.schedules).toHaveLength(1));

    act(() => result.current.beginEdit(sampleSchedule));
    act(() => result.current.setEditorState((draft) => draft === null ? null : { ...draft, name: "New draft name" }));
    expect(result.current.editorState?.name).toBe("New draft name");

    recurrenceSearchParams = new URLSearchParams({ runId: sampleSchedule.sourceRunId, edit: sampleSchedule.scheduleId });
    rerender();

    expect(result.current.editingId).toBe(sampleSchedule.scheduleId);
    expect(result.current.editorState?.name).toBe("New draft name");

    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules)
      .mockResolvedValueOnce([{ ...sampleSchedule, name: "Fresh server name" }]);
    await act(async () => result.current.reload());
    expect(result.current.schedules[0]?.name).toBe("Fresh server name");
    expect(result.current.editorState?.name).toBe("New draft name");
  });

  it("reconciles the disable dialog with the URL without rolling back local choices", async () => {
    delayPanelNavigation = true;
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);
    const { result, rerender } = renderHook(() => useRecurrenceSchedulesClient());
    await waitFor(() => expect(result.current.schedules).toHaveLength(1));

    await act(async () => result.current.toggleEnabled(sampleSchedule));
    expect(result.current.pendingDisable?.scheduleId).toBe(sampleSchedule.scheduleId);

    recurrenceSearchParams = new URLSearchParams({ disableScheduleId: sampleSchedule.scheduleId });
    rerender();
    act(() => result.current.setPendingDisable(null));
    expect(result.current.pendingDisable).toBeNull();

    recurrenceSearchParams = new URLSearchParams();
    rerender();
    recurrenceSearchParams = new URLSearchParams({ disableScheduleId: sampleSchedule.scheduleId });
    rerender();
    expect(result.current.pendingDisable?.scheduleId).toBe(sampleSchedule.scheduleId);

    recurrenceSearchParams = new URLSearchParams({ disableScheduleId: "unknown" });
    rerender();
    expect(result.current.pendingDisable).toBeNull();
  });

  it("shows visible WhyDisabled hint when mutation controls are read-only (TB-2359)", async () => {
    canMutate = false;

    render(<RecurrenceSchedulesClient />);

    const emptyState = await screen.findByTestId("recurrence-schedules-empty-state");
    const createButton = screen.getByTestId("recurrence-schedules-create-action");
    const hint = screen.getByTestId("recurrence-schedules-mutate-disabled-hint");

    expect(createButton).toBeDisabled();
    expect(hint).toHaveTextContent(enterpriseMutationControlDisabledTitle);
    expect(createButton).toHaveAttribute("aria-describedby", "recurrence-schedules-mutate-disabled-hint");
    expect(emptyState).toContainElement(hint);
  });

  it("uses buyer scope label, cadence disclosure, and action-budget row chrome (TB-1649)", async () => {
    vi.mocked(governanceApi.listArchitectureReviewRecurrenceSchedules).mockResolvedValue([sampleSchedule]);

    render(<RecurrenceSchedulesClient />);

    await waitFor(() => {
      expect(screen.getAllByRole("link", { name: "Open review" }).length).toBeGreaterThan(0);
    });

    expect(screen.getByText("Cron expression")).toBeInTheDocument();
    expect(screen.getByTestId(`recurrence-more-${sampleSchedule.scheduleId}`)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Pause" })).toBeInTheDocument();
  });
});
