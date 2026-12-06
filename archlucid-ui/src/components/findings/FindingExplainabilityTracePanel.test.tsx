import { act, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { FindingExplainabilityTracePanel } from "./FindingExplainabilityTracePanel";
import { getFindingExplainability } from "@/lib/api";
import type { FindingExplainability } from "@/types/explanation";

vi.mock("@/lib/api", () => ({ getFindingExplainability: vi.fn() }));

function trace(findingId: string, traceCompletenessRatio: number): FindingExplainability {
  return {
    findingId, traceCompletenessRatio,
    title: "Reviewed finding", engineType: "Policy", severity: "High",
    graphNodeIdsExamined: [], rulesApplied: [], decisionsTaken: [],
    alternativePathsConsidered: [], notes: [],
    evidence: { evidenceRefs: [], conclusion: "", alternativePathsConsidered: [], ruleId: "" },
  };
}

describe("FindingExplainabilityTracePanel", () => {
  it.each(["success", "failure"] as const)("keeps the current trace after an older %s arrives", async (completion) => {
    let resolveOld!: (value: FindingExplainability) => void;
    let rejectOld!: (error: Error) => void;
    const prior = new Promise<FindingExplainability>((resolve, reject) => {
      resolveOld = resolve;
      rejectOld = reject;
    });
    const read = vi.mocked(getFindingExplainability);
    read.mockReset();
    read.mockReturnValueOnce(prior).mockResolvedValueOnce(trace("f-2", 0.75));

    const { rerender } = render(<FindingExplainabilityTracePanel runId="run-a" findingId="f-1" defaultCollapsed={false} />);
    expect(read).toHaveBeenCalledWith("run-a", "f-1");

    rerender(<FindingExplainabilityTracePanel runId="run-b" findingId="f-2" defaultCollapsed={false} />);
    expect(await screen.findByText("75%")).toBeInTheDocument();

    await act(async () => {
      if (completion === "success") {
        resolveOld(trace("f-1", 0.25));
      } else {
        rejectOld(new Error("previous lookup failed"));
      }
      await prior.catch(() => undefined);
    });

    expect(screen.getByText("75%")).toBeInTheDocument();
    expect(screen.queryByText("25%")).not.toBeInTheDocument();
    expect(screen.queryByText("previous lookup failed")).not.toBeInTheDocument();
  });
});
