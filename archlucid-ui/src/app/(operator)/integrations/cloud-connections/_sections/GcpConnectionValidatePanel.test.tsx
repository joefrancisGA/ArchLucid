import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GcpConnectionValidatePanel } from "./GcpConnectionValidatePanel";

vi.mock("./GcpConnectionDataContext", () => ({
  useGcpConnectionData: () => ({
    connections: [],
    isLoading: true,
    loadError: null,
    formError: null,
    actionMessage: null,
    pollingConnectionId: null,
    canMutate: true,
    triggerRePoll: vi.fn(),
  }),
}));

describe("GcpConnectionValidatePanel (ASPECTS-FE-D-43902)", () => {
  it("shows skeleton busy chrome while connections load", () => {
    render(<GcpConnectionValidatePanel />);

    const panel = screen.getByTestId("gcp-connection-validate-panel");
    expect(panel).toHaveAttribute("aria-busy", "true");
    expect(panel).toHaveAttribute("aria-live", "polite");
    expect(screen.queryByText(/appear after you save/i)).not.toBeInTheDocument();
  });
});