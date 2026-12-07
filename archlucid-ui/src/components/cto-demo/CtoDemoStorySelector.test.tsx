import { render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { CtoDemoStorySelector } from "@/components/cto-demo/CtoDemoStorySelector";
import { BUYER_CTO_DEMO_STORY_STORAGE_KEY } from "@/lib/buyer/buyer-cto-demo-tour";

describe("CtoDemoStorySelector", () => {
  beforeEach(() => {
    sessionStorage.clear();
  });

  afterEach(() => {
    sessionStorage.clear();
  });

  it("reflects session storage after mount without a controlled story id", async () => {
    sessionStorage.setItem(BUYER_CTO_DEMO_STORY_STORAGE_KEY, "fintech");

    render(<CtoDemoStorySelector />);

    await waitFor(() => {
      expect(screen.getByTestId("cto-demo-story-option-fintech")).toHaveAttribute("aria-pressed", "true");
    });
  });

  it("uses controlled selectedStoryId during first paint", () => {
    sessionStorage.setItem(BUYER_CTO_DEMO_STORY_STORAGE_KEY, "fintech");

    render(<CtoDemoStorySelector selectedStoryId="healthcare" />);

    expect(screen.getByTestId("cto-demo-story-option-healthcare")).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByTestId("cto-demo-story-option-fintech")).toHaveAttribute("aria-pressed", "false");
  });
});