import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { HelpLazyDetails } from "@/components/help/HelpLazyDetails";

describe("HelpLazyDetails", () => {
  it("does not mount body content until the disclosure opens", async () => {
    render(
      <HelpLazyDetails
        data-testid="lazy-details"
        bodyTestId="lazy-details-body"
        summary="Show appendix"
        mountOnHash={false}
      >
        <p>Heavy markdown body</p>
      </HelpLazyDetails>,
    );

    expect(screen.queryByTestId("lazy-details-body")).toBeNull();
    expect(screen.queryByText("Heavy markdown body")).toBeNull();

    const disclosure = screen.getByTestId("lazy-details");
    expect(disclosure).toBeInstanceOf(HTMLDetailsElement);
    disclosure.open = true;
    fireEvent(disclosure, new Event("toggle", { bubbles: false }));

    await waitFor(() => {
      expect(screen.getByTestId("lazy-details-body")).toBeInTheDocument();
    });
    expect(screen.getByText("Heavy markdown body")).toBeInTheDocument();
  });

  it("mounts body content when help hash scroll opens the disclosure", async () => {
    render(
      <HelpLazyDetails
        data-testid="lazy-details"
        bodyTestId="lazy-details-body"
        summary="Show appendix"
        mountOnHash={false}
      >
        <p>Hash-linked appendix</p>
      </HelpLazyDetails>,
    );

    const disclosure = screen.getByTestId("lazy-details");
    expect(disclosure).toBeInstanceOf(HTMLDetailsElement);
    disclosure.open = true;
    window.dispatchEvent(new Event("archlucid:help-hash-scroll"));

    await waitFor(() => {
      expect(screen.getByTestId("lazy-details-body")).toBeInTheDocument();
    });
    expect(screen.getByText("Hash-linked appendix")).toBeInTheDocument();
  });

  it("does not reopen a controlled panel just because its callback changes with a hash still present", async () => {
    window.history.replaceState({}, "", "/help/report-a-problem#appendix");
    try {
      const openInitially = vi.fn();
      const { rerender } = render(
        <HelpLazyDetails summary="Appendix" open={false} onOpenChange={openInitially}>
          <p>Linked content</p>
        </HelpLazyDetails>,
      );
      expect(openInitially).toHaveBeenCalledWith(true);
      expect(await screen.findByText("Linked content")).toBeInTheDocument();

      const afterClose = vi.fn();
      rerender(
        <HelpLazyDetails summary="Appendix" open={false} onOpenChange={afterClose}>
          <p>Linked content</p>
        </HelpLazyDetails>,
      );
      expect(afterClose).not.toHaveBeenCalled();
    } finally {
      window.history.replaceState({}, "", "/");
    }
  });
});
