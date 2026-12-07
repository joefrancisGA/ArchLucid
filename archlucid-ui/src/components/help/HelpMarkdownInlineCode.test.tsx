import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const showError = vi.hoisted(() => vi.fn());

vi.mock("@/lib/toast", () => ({
  showError: (...args: unknown[]) => showError(...args),
}));

import { HelpMarkdownInlineCode } from "@/components/help/HelpMarkdownInlineCode";
import { HELP_CLIPBOARD_COPY_ERROR } from "@/lib/help/help-clipboard-copy";

describe("HelpMarkdownInlineCode (ASPECTS-FE-D-46094)", () => {
  it("surfaces clipboard failures through a live region and toast", async () => {
    const writeText = vi.fn().mockRejectedValue(new Error("denied"));
    Object.assign(navigator, { clipboard: { writeText } });

    render(<HelpMarkdownInlineCode code="archlucid login" />);

    fireEvent.click(screen.getByTestId("help-markdown-inline-code-copy"));

    await waitFor(() => {
      expect(showError).toHaveBeenCalledWith("Help inline code", HELP_CLIPBOARD_COPY_ERROR);
      expect(screen.getByTestId("help-markdown-inline-code-copy-status")).toHaveTextContent(HELP_CLIPBOARD_COPY_ERROR);
    });
  });
});