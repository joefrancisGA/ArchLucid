import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ShareOperatorLinkButton } from "@/components/ShareOperatorLinkButton";

const copyShareableOperatorLink = vi.hoisted(() => vi.fn());
const showSuccess = vi.hoisted(() => vi.fn());
const showError = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({
  usePathname: () => "/administration/users",
}));

vi.mock("@/lib/shareable-operator-link", () => ({
  buildShareableOperatorUrl: (pathname: string) => `https://example.test${pathname}`,
  copyShareableOperatorLink,
}));

vi.mock("@/lib/toast", () => ({
  showSuccess,
  showError,
}));

describe("ShareOperatorLinkButton", () => {
  beforeEach(() => {
    copyShareableOperatorLink.mockReset();
    showSuccess.mockReset();
    showError.mockReset();
  });

  it("shows an error toast when clipboard copy fails", async () => {
    copyShareableOperatorLink.mockResolvedValue(false);

    render(<ShareOperatorLinkButton />);
    fireEvent.click(screen.getByRole("button", { name: "Copy shareable link" }));

    await waitFor(() => {
      expect(showError).toHaveBeenCalledWith(
        "Could not copy link — check browser clipboard permission.",
      );
    });
    expect(showSuccess).not.toHaveBeenCalled();
  });

  it("shows success when clipboard copy succeeds", async () => {
    copyShareableOperatorLink.mockResolvedValue(true);

    render(<ShareOperatorLinkButton />);
    fireEvent.click(screen.getByRole("button", { name: "Copy shareable link" }));

    await waitFor(() => {
      expect(showSuccess).toHaveBeenCalledWith("Link copied to clipboard.");
    });
    expect(showError).not.toHaveBeenCalled();
  });
});