import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { OnboardingTour } from "@/components/OnboardingTour";
import { ARCHLUCID_ONBOARDING_TOUR_START_EVENT } from "@/lib/onboarding-tour";
import {
  ONBOARDING_TOUR_DONE_LINK_HREF,
  ONBOARDING_TOUR_DONE_LINK_LABEL,
  ONBOARDING_TOUR_WELCOME_BODY,
} from "@/lib/operator/operator-onboarding-tour-steps";

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();
  return {
    ...actual,
  usePathname: () => "/",
  redirect: vi.fn(),
    permanentRedirect: vi.fn(),
    notFound: vi.fn(),
  };
});

describe("OnboardingTour", () => {
  it("shows workflow-oriented first step copy without internal jargon", () => {
    render(<OnboardingTour />);

    act(() => {
      window.dispatchEvent(new Event(ARCHLUCID_ONBOARDING_TOUR_START_EVENT));
    });

    expect(screen.getByText("Welcome to ArchLucid")).toBeInTheDocument();
    expect(screen.getByText(ONBOARDING_TOUR_WELCOME_BODY)).toBeInTheDocument();
    expect(screen.queryByText(/manifest/i)).not.toBeInTheDocument();
  });

  it("links the final step to the in-app pilot checklist", () => {
    render(<OnboardingTour />);

    act(() => {
      window.dispatchEvent(new Event(ARCHLUCID_ONBOARDING_TOUR_START_EVENT));
    });

    for (let index = 0; index < 5; index += 1) {
      act(() => {
        screen.getByRole("button", { name: "Next" }).click();
      });
    }

    const checklistLink = screen.getByRole("link", { name: ONBOARDING_TOUR_DONE_LINK_LABEL });

    expect(checklistLink).toHaveAttribute("href", ONBOARDING_TOUR_DONE_LINK_HREF);
    expect(screen.getByText(/pilot checklist when you want a guided path/i)).toBeInTheDocument();
  });

  it("wraps keyboard focus inside the tour and restores it on Escape", () => {
    const previousUrl = window.location.href;
    const previousState = window.history.state;
    window.history.replaceState(null, "", "/");
    const rect = new DOMRect(0, 0, 100, 24);
    const getClientRects = vi.spyOn(HTMLElement.prototype, "getClientRects").mockReturnValue(
      Object.assign([rect], { item: (index: number) => index === 0 ? rect : null }),
    );

    try {
      render(
        <>
          <button type="button">Tour launcher</button>
          <OnboardingTour />
        </>,
      );
      const launcher = screen.getByRole("button", { name: "Tour launcher" });
      expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
      launcher.focus();
      act(() => {
        window.dispatchEvent(new Event(ARCHLUCID_ONBOARDING_TOUR_START_EVENT));
      });

      const skip = screen.getByRole("button", { name: "Skip" });
      const next = screen.getByRole("button", { name: "Next" });
      expect(skip).toHaveFocus();

      fireEvent.keyDown(skip, { key: "Tab", shiftKey: true });
      expect(next).toHaveFocus();
      fireEvent.keyDown(next, { key: "Tab" });
      expect(skip).toHaveFocus();

      fireEvent.keyDown(skip, { key: "Escape", isComposing: true });
      expect(screen.getByRole("dialog")).toBeInTheDocument();

      const owned = new KeyboardEvent("keydown", { key: "Escape", bubbles: true, cancelable: true });
      owned.preventDefault();
      fireEvent(skip, owned);
      expect(screen.getByRole("dialog")).toBeInTheDocument();

      fireEvent.keyDown(skip, { key: "Escape" });
      expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
      expect(launcher).toHaveFocus();
    } finally {
      getClientRects.mockRestore();
      window.history.replaceState(previousState, "", previousUrl);
    }
  });
});
