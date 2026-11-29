// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import type { ComponentPropsWithoutRef } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { FirstReviewGuideWalkthrough } from "./FirstReviewGuideWalkthrough";

const { replace, scheduleScroll } = vi.hoisted(() => ({ replace: vi.fn(), scheduleScroll: vi.fn() }));
const pathname = "/architecture/first-review-guide";

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/first-review-guide",
  useRouter: () => ({ replace }),
  useSearchParams: () => new URLSearchParams("projectId=example"),
}));
vi.mock("next/link", () => ({
  default: (props: ComponentPropsWithoutRef<"a">) => <a {...props} />,
}));
vi.mock("@/lib/scroll-deep-link-target-into-view", () => ({
  scheduleScrollDeepLinkTargetIntoView: scheduleScroll,
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("first-review walkthrough focus", () => {
  it.each(["step card", "step link"])("writes and scrolls once on focus of the %s", (target) => {
    render(
      <FirstReviewGuideWalkthrough
        steps={[{
          index: 1,
          title: "Define the architecture",
          explanation: "Describe the system.",
          status: "not-started",
          statusLabel: "Not started",
          actionLabel: "Start review",
          actionHref: "/architecture/reviews/new",
          isNextStep: true,
        }]}
        isPending={false}
        isError={false}
        announceProgress={false}
        progressPhase="not-started"
      />,
    );

    const element = target === "step link"
      ? screen.getByRole("link", { name: "Start review" })
      : screen.getByTestId("first-review-guide-next-step");
    fireEvent.focus(element);

    expect(replace).toHaveBeenCalledTimes(1);
    expect(replace).toHaveBeenCalledWith(`${pathname}?projectId=example&guideStep=2`, { scroll: false });
    expect(scheduleScroll).toHaveBeenCalledTimes(1);
    expect(scheduleScroll).toHaveBeenCalledWith("first-review-guide-step-2");
  });
});
