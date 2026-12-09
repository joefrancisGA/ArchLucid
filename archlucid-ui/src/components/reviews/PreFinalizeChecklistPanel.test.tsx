import { act, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { PreFinalizeChecklistPanel } from "./PreFinalizeChecklistPanel";

const effectiveDoorMock = vi.hoisted(() => ({ value: "career" as "career" | "rehearsal" }));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: true }),
}));

vi.mock("@/hooks/use-effective-working-career-rehearsal-door", () => ({
  useEffectiveWorkingCareerRehearsalDoor: () => ({
    door: effectiveDoorMock.value,
    effectiveDoor: effectiveDoorMock.value,
    mounted: true,
  }),
}));

const healthReadyMock = vi.fn();

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: () => healthReadyMock(),
}));

vi.mock("@/lib/api/pre-finalize-checklist", () => ({
  getPreFinalizeChecklist: vi.fn(),
}));

vi.mock("@/app/(operator)/governance/findings/GovernanceFindingsQueueQuietEnginesHint", () => ({
  GovernanceFindingsQueueQuietEnginesHint: ({ scopedRunId }: { scopedRunId: string | null }) => (
    <div data-testid="pre-finalize-quiet-engines">{scopedRunId}</div>
  ),
}));

import { getPreFinalizeChecklist } from "@/lib/api/pre-finalize-checklist";

describe("PreFinalizeChecklistPanel", () => {
  beforeEach(() => {
    effectiveDoorMock.value = "career";
    healthReadyMock.mockReturnValue({
      data: { preCommitGateEnabled: true, status: "Healthy", entries: [] },
    });
  });

  it("renders nothing when the manifest is already finalized", () => {
    const { container } = render(
      <PreFinalizeChecklistPanel runId="run-1" manifestFinalized />,
    );

    expect(container).toBeEmptyDOMElement();
  });

  it("suppresses Ready to finalize label on Working Career + Simulator (CG-030)", async () => {
    vi.mocked(getPreFinalizeChecklist).mockResolvedValue({
      runId: "run-1",
      readyToFinalize: true,
      advisoryCount: 0,
      blockingCount: 0,
      items: [],
    });

    render(
      <PreFinalizeChecklistPanel
        runId="run-1"
        manifestFinalized={false}
        structuralExecutionMode="Simulator"
      />,
    );

    expect(await screen.findByText("Review before finalize")).toBeInTheDocument();
    expect(screen.queryByText("Ready to finalize")).not.toBeInTheDocument();
  });

  it("suppresses Ready to finalize label when pre-commit gate is disabled (CG-030 / LP-18)", async () => {
    healthReadyMock.mockReturnValue({
      data: { preCommitGateEnabled: false, status: "Healthy", entries: [] },
    });
    vi.mocked(getPreFinalizeChecklist).mockResolvedValue({
      runId: "run-1",
      readyToFinalize: true,
      advisoryCount: 0,
      blockingCount: 0,
      items: [],
    });

    render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);

    expect(await screen.findByText("Review before finalize")).toBeInTheDocument();
    expect(screen.queryByText("Ready to finalize")).not.toBeInTheDocument();
  });

  it("suppresses Ready to finalize label on Working Rehearsal door (AS-079)", async () => {
    effectiveDoorMock.value = "rehearsal";
    vi.mocked(getPreFinalizeChecklist).mockResolvedValue({
      runId: "run-1",
      readyToFinalize: true,
      advisoryCount: 0,
      blockingCount: 0,
      items: [],
    });

    render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);

    expect(await screen.findByText("Review before finalize")).toBeInTheDocument();
    expect(screen.queryByText("Ready to finalize")).not.toBeInTheDocument();
  });

  it("does not show a previous review's delayed readiness on the selected review", async () => {
    const previous = { runId: "run-1", readyToFinalize: true, advisoryCount: 0, blockingCount: 0, items: [] };
    const current = { ...previous, runId: "run-2", readyToFinalize: false, blockingCount: 1 };
    let finishPrevious!: (response: typeof previous) => void;
    vi.mocked(getPreFinalizeChecklist)
      .mockReturnValueOnce(new Promise((resolve) => { finishPrevious = resolve; }))
      .mockResolvedValueOnce(current);

    const { rerender } = render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);
    rerender(<PreFinalizeChecklistPanel runId="run-2" manifestFinalized={false} />);
    expect(await screen.findByText("Review before finalize")).toBeInTheDocument();

    await act(async () => finishPrevious(previous));
    expect(screen.getByText("Review before finalize")).toBeInTheDocument();
    expect(screen.queryByText("Ready to finalize")).not.toBeInTheDocument();
  });

  it("clears loaded readiness while another review is loading", async () => {
    vi.mocked(getPreFinalizeChecklist)
      .mockResolvedValueOnce({ runId: "run-1", readyToFinalize: true, advisoryCount: 0, blockingCount: 0, items: [] })
      .mockReturnValueOnce(new Promise(() => {}));

    const { rerender } = render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);
    expect(await screen.findByText("Ready to finalize")).toBeInTheDocument();

    rerender(<PreFinalizeChecklistPanel runId="run-2" manifestFinalized={false} />);
    expect(screen.getByText("Loading pre-finalize checklist…")).toBeInTheDocument();
    expect(screen.queryByText("Ready to finalize")).not.toBeInTheDocument();
  });

  it("shows checklist rows when pre-finalize checks return data", async () => {
    vi.mocked(getPreFinalizeChecklist).mockResolvedValue({
      runId: "run-1",
      readyToFinalize: false,
      advisoryCount: 1,
      blockingCount: 1,
      items: [
        {
          itemId: "technology-baseline-assumed",
          title: "Technology baseline confirmed",
          detail: "1 technology row still marked Assumed.",
          status: "Blocking",
          count: 1,
        },
        {
          itemId: "evidence-linkage-gaps",
          title: "Finding evidence linkage",
          detail: "1 high-severity finding lacks evidence linkage anchors.",
          status: "Advisory",
          count: 1,
        },
      ],
    });

    render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);

    expect(await screen.findByTestId("pre-finalize-checklist-items")).toBeInTheDocument();
    expect(screen.getByTestId("pre-finalize-quiet-engines")).toHaveTextContent("run-1");
    expect(screen.getByText("Review before finalize")).toBeInTheDocument();
    expect(screen.getByText("Technology baseline confirmed")).toBeInTheDocument();
    expect(screen.getByText("Finding evidence linkage")).toBeInTheDocument();
  });

  it("renders AI-06 unproven rule bullets for policy pack coverage proof", async () => {
    vi.mocked(getPreFinalizeChecklist).mockResolvedValue({
      runId: "run-1",
      readyToFinalize: false,
      advisoryCount: 1,
      blockingCount: 0,
      items: [
        {
          itemId: "policy-pack-coverage-proof",
          title: "Policy pack evaluation coverage",
          detail:
            "1 assigned pack(s) lack evaluation proof — evidence of scope, not compliance certification. Unproven rules: agent-registry-001 (GPI manifest): missing surface; agent-gate-003 (SecureNow path): no finding.",
          status: "Advisory",
          count: 1,
        },
      ],
    });

    render(<PreFinalizeChecklistPanel runId="run-1" manifestFinalized={false} />);

    expect(await screen.findByTestId("policy-pack-coverage-unproven-rules")).toBeInTheDocument();
    expect(screen.getByText("AI-06 rules needing proof")).toBeInTheDocument();
    expect(screen.getByText(/agent-registry-001/)).toBeInTheDocument();
    expect(screen.getByText(/agent-gate-003/)).toBeInTheDocument();
    expect(screen.getByTestId("policy-pack-coverage-proof-disposition-link")).toHaveAttribute(
      "href",
      expect.stringContaining("run-1"),
    );
  });
});
