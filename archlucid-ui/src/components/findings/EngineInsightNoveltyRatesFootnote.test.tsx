import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const workspaceModeMock = vi.hoisted(() => ({ isWorkingMode: true }));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => workspaceModeMock,
}));

vi.mock("@/lib/api/engine-insight-novelty-rates-api", () => ({
  getEngineInsightNoveltyRates: vi.fn(),
}));

import { EngineInsightNoveltyRatesFootnote } from "@/components/findings/EngineInsightNoveltyRatesFootnote";
import { getEngineInsightNoveltyRates } from "@/lib/api/engine-insight-novelty-rates-api";

describe("EngineInsightNoveltyRatesFootnote", () => {
  beforeEach(() => {
    workspaceModeMock.isWorkingMode = true;
    vi.mocked(getEngineInsightNoveltyRates).mockReset();
  });

  it("surfaces unavailable status when novelty rates fetch fails", async () => {
    vi.mocked(getEngineInsightNoveltyRates).mockRejectedValue(new Error("network"));

    render(<EngineInsightNoveltyRatesFootnote />);

    const status = await screen.findByTestId("engine-insight-novelty-rates-footnote-unavailable");
    expect(status).toHaveAttribute("role", "status");
    expect(status).toHaveTextContent(/temporarily unavailable/i);

    await waitFor(() => {
      expect(getEngineInsightNoveltyRates).toHaveBeenCalled();
    });
  });
});