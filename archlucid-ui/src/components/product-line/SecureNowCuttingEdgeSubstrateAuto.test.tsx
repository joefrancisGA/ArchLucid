import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-cutting-edge-execution-mode-unavailable-copy";

vi.mock("@/hooks/use-agent-execution-mode", () => ({
  useAgentExecutionMode: vi.fn(),
}));

import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";

describe("SecureNowCuttingEdgeSubstrateAuto", () => {
  it("shows execution-mode-unavailable when mode is null after load", () => {
    vi.mocked(useAgentExecutionMode).mockReturnValue({
      mode: null,
      isSimulator: false,
      isLoading: false,
    });

    render(<SecureNowCuttingEdgeSubstrateAuto testId="sample-cutting-edge-substrate" />);

    expect(screen.getByTestId("sample-cutting-edge-substrate-execution-mode-unavailable")).toHaveTextContent(
      SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE,
    );
  });
});