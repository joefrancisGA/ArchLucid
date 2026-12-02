import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { QuickDecisionAdditionalFindingsList } from "@/components/QuickDecisionAdditionalFindingsList";

describe("QuickDecisionAdditionalFindingsList", () => {
  it("renders a plain list when below the virtualize threshold", () => {
    render(
      <QuickDecisionAdditionalFindingsList
        findings={["a", "b"]}
        renderFinding={(finding) => <li key={finding}>{finding}</li>}
      />,
    );

    expect(screen.getByText("a")).toBeInTheDocument();
    expect(screen.getByText("b")).toBeInTheDocument();
    expect(screen.queryByTestId("quick-decision-additional-findings-virtual-list")).toBeNull();
  });

  it("virtualizes when there are many findings", () => {
    const findings = Array.from({ length: 12 }, (_, index) => `finding-${index}`);

    render(
      <QuickDecisionAdditionalFindingsList
        findings={findings}
        renderFinding={(finding, rowStyle) => <li key={finding} style={rowStyle}>{finding}</li>}
      />,
    );

    expect(screen.getByTestId("quick-decision-additional-findings-virtual-list")).toBeInTheDocument();
  });

  it("renders one positioned list item per visible virtual finding", async () => {
    const height = vi.spyOn(HTMLElement.prototype, "clientHeight", "get").mockReturnValue(288);
    const width = vi.spyOn(HTMLElement.prototype, "clientWidth", "get").mockReturnValue(800);

    try {
      render(
        <QuickDecisionAdditionalFindingsList
          findings={Array.from({ length: 12 }, (_, index) => `finding-${index}`)}
          renderFinding={(finding, rowStyle) => <li key={finding} style={rowStyle}>{finding}</li>}
        />,
      );

      const first = (await screen.findByText("finding-0")).closest("li");
      expect(first?.parentElement).toBe(screen.getByRole("list"));
      expect(first).toHaveStyle({ position: "absolute", transform: "translateY(0px)" });
      expect(screen.getByRole("list").querySelector("li li")).toBeNull();
    } finally {
      height.mockRestore();
      width.mockRestore();
    }
  });
});
