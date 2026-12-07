import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const showError = vi.hoisted(() => vi.fn());

vi.mock("@/lib/toast", () => ({
  showError: (...args: unknown[]) => showError(...args),
}));

import { HelpMarkdownCodeBlock } from "@/components/help/HelpMarkdownCodeBlock";
import { HELP_CLIPBOARD_COPY_ERROR } from "@/lib/help/help-clipboard-copy";

describe("HelpMarkdownCodeBlock (ASPECTS-FE-D-46093)", () => {
  it("surfaces clipboard failures through a live region and toast", async () => {
    const writeText = vi.fn().mockRejectedValue(new Error("denied"));
    Object.assign(navigator, { clipboard: { writeText } });

    render(<HelpMarkdownCodeBlock code="echo hello" language="bash" />);

    fireEvent.click(screen.getByTestId("help-markdown-code-block-copy"));

    await waitFor(() => {
      expect(showError).toHaveBeenCalledWith("Help code block", HELP_CLIPBOARD_COPY_ERROR);
      expect(screen.getByTestId("help-markdown-code-block-copy-status")).toHaveTextContent(HELP_CLIPBOARD_COPY_ERROR);
    });
  });
});