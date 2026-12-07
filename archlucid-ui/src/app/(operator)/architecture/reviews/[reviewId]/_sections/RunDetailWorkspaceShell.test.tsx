import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { CollapsibleSection } from "@/components/CollapsibleSection";

import {
  RunDetailWorkspaceDisclosureControls,
  RunDetailWorkspaceDisclosureProvider,
} from "./RunDetailWorkspaceShell";

describe("RunDetailWorkspaceDisclosureControls", () => {
  it("renders outline buttons only inside the disclosure provider", () => {
    const { container: outsideProvider } = render(<RunDetailWorkspaceDisclosureControls />);

    expect(outsideProvider).toBeEmptyDOMElement();

    render(
      <RunDetailWorkspaceDisclosureProvider>
        <details data-workspace-disclosure>
          <summary>Section A</summary>
        </details>
        <RunDetailWorkspaceDisclosureControls />
      </RunDetailWorkspaceDisclosureProvider>,
    );

    const expandButton = screen.getByRole("button", { name: "Expand all" });
    const collapseButton = screen.getByRole("button", { name: "Collapse all" });

    expect(expandButton).toHaveClass("border");
    expect(collapseButton).toHaveClass("border");

    const disclosure = document.querySelector<HTMLDetailsElement>("details[data-workspace-disclosure]");

    expect(disclosure?.open).toBe(false);

    fireEvent.click(expandButton);

    expect(disclosure?.open).toBe(true);

    fireEvent.click(collapseButton);

    expect(disclosure?.open).toBe(false);
  });

  it("drives CollapsibleSection open state from expand/collapse-all", () => {
    render(
      <RunDetailWorkspaceDisclosureProvider>
        <CollapsibleSection title="Workspace section" sectionTestId="workspace-collapsible">
          <p>Body</p>
        </CollapsibleSection>
        <RunDetailWorkspaceDisclosureControls />
      </RunDetailWorkspaceDisclosureProvider>,
    );

    const section = () => screen.getByTestId("workspace-collapsible");

    expect(section()).not.toHaveAttribute("open");

    fireEvent.click(screen.getByRole("button", { name: "Expand all" }));

    expect(section()).toHaveAttribute("open");

    fireEvent.click(screen.getByRole("button", { name: "Collapse all" }));

    expect(section()).not.toHaveAttribute("open");
  });
});
