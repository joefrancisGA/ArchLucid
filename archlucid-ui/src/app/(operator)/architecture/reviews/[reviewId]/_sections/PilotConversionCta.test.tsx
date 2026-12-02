import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";

import { SETTINGS_BILLING_PATH } from "@/lib/billing-and-plans-help-route";
import { PilotConversionCta } from "./PilotConversionCta";

it("leads the blocked pilot to paid plan selection before starting checkout", () => {
  render(<PilotConversionCta trialActive blocksAdditionalLlmExecution />);

  expect(screen.getByRole("link", { name: "See paid plans" })).toHaveAttribute(
    "href",
    `${SETTINGS_BILLING_PATH}#billing-plans`,
  );
  expect(screen.getByRole("link", { name: "Request quote" })).toBeInTheDocument();
  expect(screen.queryByRole("button", { name: "Convert to paid" })).not.toBeInTheDocument();
});

it("does not show a conversion CTA when trial execution is not blocked", () => {
  render(<PilotConversionCta trialActive blocksAdditionalLlmExecution={false} />);

  expect(screen.queryByRole("link", { name: "See paid plans" })).not.toBeInTheDocument();
});
