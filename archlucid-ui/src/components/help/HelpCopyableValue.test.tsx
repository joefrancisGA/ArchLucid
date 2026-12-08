import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const showError = vi.hoisted(() => vi.fn());

vi.mock("@/lib/toast", () => ({
  showError: (...args: unknown[]) => showError(...args),
}));

import { HelpCopyableValue } from "@/components/help/HelpCopyableValue";
import { HELP_CLIPBOARD_COPY_ERROR } from "@/lib/help/help-clipboard-copy";

describe("HelpCopyableValue (ASPECTS-FE-D-46084)", () => {
  it("announces clipboard success and failure in a live region", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.assign(navigator, { clipboard: { writeText } });

    render(<HelpCopyableValue label="Tenant ID" value="tenant-abc" testId="help-copyable-value" />);

    fireEvent.click(screen.getByTestId("help-copyable-value-copy"));

    await waitFor(() => {
      expect(screen.getByTestId("help-copyable-value-copy-status")).toHaveTextContent(
        "Tenant ID copied to clipboard.",
      );
    });

    writeText.mockRejectedValueOnce(new Error("denied"));
    showError.mockReset();

    fireEvent.click(screen.getByTestId("help-copyable-value-copy"));

    await waitFor(() => {
      expect(showError).toHaveBeenCalledWith("Tenant ID", HELP_CLIPBOARD_COPY_ERROR);
      expect(screen.getByTestId("help-copyable-value-copy-status")).toHaveTextContent(HELP_CLIPBOARD_COPY_ERROR);
    });
  });
});