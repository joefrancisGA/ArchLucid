import type { ReactNode } from "react";
import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RunAgentForensicsSection } from "@/components/runs/RunAgentForensicsSection";
import { getRunToolInvocationForensics } from "@/lib/api";

vi.mock("@/lib/api", () => ({
  getRunTraces: vi.fn().mockResolvedValue({ traces: [] }),
  getRunAgentEvaluation: vi.fn().mockResolvedValue(null),
  getRunToolInvocationForensics: vi.fn(),
}));

vi.mock("@/components/runs/RunAgentForensicsCollapsibleShell", () => ({
  RunAgentForensicsCollapsibleShell: ({ children }: { children: ReactNode }) => <>{children}</>,
}));

describe("RunAgentForensicsSection", () => {
  beforeEach(() => {
    vi.mocked(getRunToolInvocationForensics).mockReset();
  });

  it("distinguishes unavailable invocation diagnostics from a successful empty result", async () => {
    vi.mocked(getRunToolInvocationForensics).mockRejectedValueOnce(new Error("Unexpected upstream problem"));

    render(await RunAgentForensicsSection({ runId: "review-1" }));

    expect(screen.getByText("Tool invocation diagnostics could not be loaded.")).toBeInTheDocument();
    expect(screen.queryByText("Unexpected upstream problem")).not.toBeInTheDocument();
    expect(screen.getByText(/No execution traces/)).toBeInTheDocument();
  });

  it("keeps a successful empty invocation result quiet", async () => {
    vi.mocked(getRunToolInvocationForensics).mockResolvedValueOnce({
      rows: [], completenessDisclaimer: "Invocation diagnostics completed.",
    });

    render(await RunAgentForensicsSection({ runId: "review-1" }));

    expect(screen.queryByText("Tool invocation diagnostics could not be loaded.")).not.toBeInTheDocument();
    expect(screen.queryByText("Tool and external invocation forensics (diagnostics)")).not.toBeInTheDocument();
  });
});
