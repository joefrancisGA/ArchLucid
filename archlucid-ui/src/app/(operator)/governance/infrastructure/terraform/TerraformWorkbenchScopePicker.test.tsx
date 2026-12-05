import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, expect, it, vi } from "vitest";

import { TerraformWorkbenchScopePicker } from "./TerraformWorkbenchScopePicker";

const { push, load } = vi.hoisted(() => ({ push: vi.fn(), load: vi.fn() }));
vi.mock("next/navigation", () => ({ useRouter: () => ({ push }) }));
vi.mock("@/lib/infra-evidence/infra-evidence-hub-api", () => ({ fetchCloudResourceExplorerPage: load }));

beforeEach(() => {
  push.mockReset();
  load.mockReset();
});

it("does not navigate while composing and keeps scope options outside the Tab sequence", async () => {
  const cloudResourceId = "11111111-1111-4111-8111-111111111111";
  load.mockResolvedValue({
    items: [{ cloudResourceId, displayName: "Storage example", externalResourceId: "/a", resourceType: "Storage" }],
  });
  render(<TerraformWorkbenchScopePicker />);
  const input = screen.getByRole("combobox");
  fireEvent.change(input, { target: { value: "Storage" } });
  const option = await screen.findByRole("option", { name: /Storage example/i });
  fireEvent.keyDown(input, { key: "ArrowDown" });
  expect(input).toHaveAttribute("aria-activedescendant", option.id);
  expect(fireEvent.keyDown(input, { key: "Enter", isComposing: true })).toBe(true);
  expect(push).not.toHaveBeenCalled();
  expect(option.tabIndex).toBe(-1);
  fireEvent.keyDown(input, { key: "Enter" });
  expect(push).toHaveBeenCalledExactlyOnceWith(expect.stringContaining(cloudResourceId));
});

it.each([
  ["empty", "No matching cloud resources."],
  ["failed", "Cloud resource search failed. Change the search to try again."],
] as const)("explains the %s resource search result without opening an empty listbox", async (outcome, message) => {
  if (outcome === "empty") {
    load.mockResolvedValue({ items: [] });
  } else {
    load.mockRejectedValue(new Error("Lookup unavailable"));
  }
  render(<TerraformWorkbenchScopePicker />);
  const input = screen.getByRole("combobox");
  fireEvent.change(input, { target: { value: "Storage" } });

  expect(await screen.findByText(message)).toHaveAttribute("role", "status");
  expect(input).toHaveAttribute("aria-expanded", "false");
  expect(input).not.toHaveAttribute("aria-controls");
  expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
  expect(push).not.toHaveBeenCalled();
});

it("reports a pending lookup as status, not as a selectable option", async () => {
  load.mockReturnValue(new Promise(() => {}));
  render(<TerraformWorkbenchScopePicker />);
  const input = screen.getByRole("combobox");
  fireEvent.change(input, { target: { value: "Storage" } });

  expect(await screen.findByText("Searching cloud resources…")).toHaveAttribute("role", "status");
  expect(input).toHaveAttribute("aria-busy", "true");
  expect(input).toHaveAttribute("aria-expanded", "false");
  expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
});
