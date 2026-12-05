import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { HelpAzurePermissionsSetupSection } from "@/app/(operator)/help/_sections/HelpAzurePermissionsSetupSection";

describe("HelpAzurePermissionsSetupSection", () => {
  const clipboardDescriptor = Object.getOwnPropertyDescriptor(navigator, "clipboard");

  afterEach(() => {
    if (clipboardDescriptor) {
      Object.defineProperty(navigator, "clipboard", clipboardDescriptor);
    } else {
      Reflect.deleteProperty(navigator, "clipboard");
    }
  });

  it("falls back to YOUR_SUBSCRIPTION_ID when subscriptionId is not a GUID", () => {
    render(<HelpAzurePermissionsSetupSection subscriptionId="'; rm -rf /" />);

    fireEvent.click(screen.getByRole("tab", { name: "Azure CLI" }));

    expect(screen.getByText(/YOUR_SUBSCRIPTION_ID/)).toBeInTheDocument();
    expect(screen.queryByText("'; rm -rf /")).not.toBeInTheDocument();
  });

  it("reports a blocked clipboard and tells the reader how to copy manually", async () => {
    Object.defineProperty(navigator, "clipboard", {
      configurable: true,
      value: { writeText: vi.fn().mockRejectedValue(new Error("Clipboard blocked")) },
    });
    render(<HelpAzurePermissionsSetupSection />);
    fireEvent.click(screen.getByRole("tab", { name: "Azure CLI" }));
    fireEvent.click(screen.getByRole("button", { name: "Copy Azure CLI setup script" }));

    const feedback = await screen.findByText("Could not copy the script. Select and copy it manually.");
    expect(feedback).toHaveAttribute("role", "status");
    expect(feedback).toBeVisible();
    expect(screen.getByText(/YOUR_SUBSCRIPTION_ID/)).toBeVisible();
  });

  it("keeps the latest clipboard result when an earlier attempt settles later", async () => {
    const earlier = Promise.withResolvers<void>();
    const writeText = vi.fn()
      .mockReturnValueOnce(earlier.promise)
      .mockRejectedValueOnce(new Error("Clipboard blocked"));
    Object.defineProperty(navigator, "clipboard", { configurable: true, value: { writeText } });
    render(<HelpAzurePermissionsSetupSection />);
    fireEvent.click(screen.getByRole("tab", { name: "Azure CLI" }));
    const button = screen.getByRole("button", { name: "Copy Azure CLI setup script" });
    fireEvent.click(button);
    fireEvent.click(button);

    const feedback = await screen.findByText("Could not copy the script. Select and copy it manually.");
    await act(async () => {
      earlier.resolve();
      await earlier.promise;
    });
    expect(feedback).toBeVisible();
    expect(screen.queryByText("Copied")).not.toBeInTheDocument();
  });

  it("announces a successful clipboard write", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, "clipboard", { configurable: true, value: { writeText } });
    render(<HelpAzurePermissionsSetupSection />);
    fireEvent.click(screen.getByRole("tab", { name: "Azure CLI" }));
    fireEvent.click(screen.getByRole("button", { name: "Copy Azure CLI setup script" }));

    expect(await screen.findByText("Azure CLI setup script copied to clipboard.")).toHaveAttribute("role", "status");
    expect(writeText).toHaveBeenCalledExactlyOnceWith(expect.stringContaining("YOUR_SUBSCRIPTION_ID"));
  });
});
