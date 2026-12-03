import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";

import { HELP_HUB_SKIP_LINK_LABEL } from "@/lib/help/help-hub-page-copy";

import HelpHubLoading from "./loading";

it("gives the help skip link a focusable destination while the hub loads", () => {
  render(<HelpHubLoading />);
  const skipLink = screen.getByRole("link", { name: HELP_HUB_SKIP_LINK_LABEL });
  const href = skipLink.getAttribute("href");

  expect(href).toMatch(/^#.+/);
  const destination = document.getElementById(href?.slice(1) ?? "");
  expect(destination).toContainElement(screen.getByTestId("help-hub-loading-skeleton"));
  expect(destination).toHaveAttribute("tabindex", "-1");
});
