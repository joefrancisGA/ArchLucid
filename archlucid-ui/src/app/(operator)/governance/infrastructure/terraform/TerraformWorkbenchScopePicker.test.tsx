import { fireEvent, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import { TerraformWorkbenchScopePicker } from "./TerraformWorkbenchScopePicker";

const { push, load } = vi.hoisted(() => ({ push: vi.fn(), load: vi.fn() }));
vi.mock("next/navigation", () => ({ useRouter: () => ({ push }) }));
vi.mock("@/lib/infra-evidence/infra-evidence-hub-api", () => ({ fetchCloudResourceExplorerPage: load }));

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
