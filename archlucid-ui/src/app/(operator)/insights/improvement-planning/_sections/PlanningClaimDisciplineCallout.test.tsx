/**
 * @vitest-environment jsdom
 */
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { PlanningClaimDisciplineCallout } from "@/app/(operator)/insights/improvement-planning/_sections/PlanningClaimDisciplineCallout";
import { PLANNING_CLAIM_DISCIPLINE } from "@/lib/planning-evidence-copy";

const DISMISS_KEY = "archlucid_planning_claim_discipline_dismissed_v1";

describe("PlanningClaimDisciplineCallout", () => {
  beforeEach(() => {
    window.localStorage.removeItem(DISMISS_KEY);
  });

  it("shows the amber callout until dismissed, then a residual honesty line", async () => {
    render(<PlanningClaimDisciplineCallout />);

    expect(await screen.findByTestId("planning-claim-discipline")).toBeInTheDocument();
    expect(screen.getByText(PLANNING_CLAIM_DISCIPLINE)).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: /dismiss/i }));

    await waitFor(() => {
      expect(screen.queryByTestId("planning-claim-discipline")).not.toBeInTheDocument();
    });

    expect(screen.getByTestId("planning-claim-discipline-residual")).toHaveTextContent(PLANNING_CLAIM_DISCIPLINE);
    expect(window.localStorage.getItem(DISMISS_KEY)).toBe("1");
  });

  it("keeps the disclosure usable when the browser denies storage", () => {
    const originalGet = Storage.prototype.getItem;
    const originalSet = Storage.prototype.setItem;
    const getItem = vi.spyOn(Storage.prototype, "getItem").mockImplementation(function (this: Storage, key) {
      if (key === DISMISS_KEY) {
        throw new DOMException("Storage unavailable", "SecurityError");
      }

      return originalGet.call(this, key);
    });
    const setItem = vi.spyOn(Storage.prototype, "setItem").mockImplementation(function (this: Storage, key, value) {
      if (key === DISMISS_KEY) {
        throw new DOMException("Storage unavailable", "SecurityError");
      }

      originalSet.call(this, key, value);
    });

    try {
      render(<PlanningClaimDisciplineCallout />);
      fireEvent.click(screen.getByRole("button", { name: /dismiss/i }));

      expect(screen.getByTestId("planning-claim-discipline-residual")).toHaveTextContent(PLANNING_CLAIM_DISCIPLINE);
    } finally {
      getItem.mockRestore();
      setItem.mockRestore();
    }
  });
});
