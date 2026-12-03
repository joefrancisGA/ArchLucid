import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";

import { OperatorShellTopBarMoreMenu } from "@/components/shell/OperatorShellTopBarMoreMenu";

vi.mock("next/navigation", () => ({ usePathname: () => "/reviews" }));

afterEach(() => window.history.replaceState(null, "", "/"));

it("focuses the first tool on open and restores the trigger on Escape", async () => {
  render(<OperatorShellTopBarMoreMenu><button type="button">Theme</button></OperatorShellTopBarMoreMenu>);

  const trigger = screen.getByRole("button", { name: "More shell tools" });
  trigger.focus();
  fireEvent.click(trigger);
  const tool = screen.getByRole("button", { name: "Theme" });
  expect(screen.getByRole("dialog", { name: "More shell tools" })).toContainElement(tool);
  expect(tool).toHaveFocus();

  fireEvent.keyDown(tool, { key: "Escape" });

  expect(screen.queryByRole("dialog")).toBeNull();
  await waitFor(() => expect(trigger).toHaveFocus());
});
