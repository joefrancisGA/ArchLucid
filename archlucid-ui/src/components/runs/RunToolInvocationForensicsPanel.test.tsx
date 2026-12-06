import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunToolInvocationForensicsPanel } from "@/components/runs/RunToolInvocationForensicsPanel";

import { RunToolInvocationForensicsRawCell } from "./RunToolInvocationForensicsRawCell";
import { RUN_TOOL_INVOCATION_FORENSICS_TRACE_ID_PARAM } from "@/lib/runs/run-tool-invocation-forensics-trace-disclosure-url";

vi.mock("next/navigation", () => ({ usePathname: () => "/architecture/reviews/run-a" }));
vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ isAuthorityLoading: false, callerAuthorityRank: 100 }),
}));

describe("RunToolInvocationForensicsPanel", () => {
  it("renders nothing when there are no rows", () => {
    const { container } = render(
      <RunToolInvocationForensicsPanel
        hasTraceBlobPersistenceFailure={false}
        completenessDisclaimer="No rows."
        rows={[]}
        traceRawByTraceId={{}}
      />,
    );

    expect(container).toBeEmptyDOMElement();
  });

  it("keeps the selected diagnostic disclosure through browser toggles and switches rows once", () => {
    const param = RUN_TOOL_INVOCATION_FORENSICS_TRACE_ID_PARAM;
    window.history.replaceState({}, "", `/architecture/reviews/run-a?${param}=t1`);
    render(
      <>
        <RunToolInvocationForensicsRawCell traceId="t1" snapshot={{ userPrompt: "Example one" }} />
        <RunToolInvocationForensicsRawCell traceId="t2" snapshot={{ userPrompt: "Example two" }} />
      </>,
    );
    const [firstSummary, secondSummary] = screen.getAllByText("View raw");
    const first = firstSummary.closest("details")!;
    const second = secondSummary.closest("details")!;
    expect(first).toHaveAttribute("open");
    fireEvent(first, new Event("toggle"));
    expect(first).toHaveAttribute("open");

    fireEvent.click(secondSummary);
    fireEvent(first, new Event("toggle"));
    fireEvent(second, new Event("toggle"));
    expect(first).not.toHaveAttribute("open");
    expect(second).toHaveAttribute("open");
    expect(new URLSearchParams(window.location.search).get(param)).toBe("t2");
  });

  it("renders invocation table and blob warning", () => {
    render(
      <RunToolInvocationForensicsPanel
        hasTraceBlobPersistenceFailure={true}
        completenessDisclaimer="Trace-derived rows only."
        rows={[
          {
            traceId: "t1",
            taskId: "task-1",
            agentType: "Topology",
            toolName: "topology-agent",
            argsPreview: "analyze topology",
            outcome: "Succeeded",
            durationMs: null,
            blobUploadFailed: false,
            invokedAtUtc: "2026-05-01T12:00:00Z",
          },
        ]}
        traceRawByTraceId={{
          t1: { userPrompt: "analyze topology", rawResponse: "{}" },
        }}
      />,
    );

    expect(screen.getByText("Tool and external invocation forensics (diagnostics)")).toBeInTheDocument();
    expect(screen.getByText("topology-agent")).toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent(/blob upload failure/i);
  });
});
