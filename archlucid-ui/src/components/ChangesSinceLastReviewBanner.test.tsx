import { fireEvent, render, screen } from "@testing-library/react";
import { axe, toHaveNoViolations } from "jest-axe";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const BACKUP_ENV = process.env;

const changesSinceLastReviewSearch = { value: "" };

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-1",
  useSearchParams: () => new URLSearchParams(changesSinceLastReviewSearch.value),
}));

import { ChangesSinceLastReviewBanner } from "./ChangesSinceLastReviewBanner";

expect.extend(toHaveNoViolations);

describe("ChangesSinceLastReviewBanner", () => {
  beforeEach(() => {
    changesSinceLastReviewSearch.value = "";
    vi.resetModules();
  });

  afterEach(() => {
    process.env = { ...BACKUP_ENV };
    vi.restoreAllMocks();
  });

  it("renders comparison link with baseline and target run ids", () => {
    render(
      <ChangesSinceLastReviewBanner
        priorReviewDateLabel="May 9, 2026"
        priorRunId="prior-run"
        currentRunId="current-run"
        copy={{
          netChangeLine: "+1 new findings, -2 resolved",
          severityShiftLine: "1 new Critical, 2 resolved Medium",
        }}
      />,
    );

    fireEvent.click(screen.getByText(/Compared to your previous review on May 9, 2026/i));

    expect(screen.getByText("+1 new findings, -2 resolved")).toBeInTheDocument();
    expect(screen.getByText("1 new Critical, 2 resolved Medium")).toBeInTheDocument();

    const link = screen.getByRole("link", { name: /open full comparison/i });

    expect(link).toHaveAttribute(
      "href",
      "/insights/compare-two-reviews?leftRunId=prior-run&rightRunId=current-run",
    );
  });

  it("uses buyer-polished compare link label and friendly query keys when demo chrome is enabled", async () => {
    process.env = { ...BACKUP_ENV, NEXT_PUBLIC_DEMO_MODE: "true", NEXT_PUBLIC_DEMO_STATIC_OPERATOR: "false" };

    const { ChangesSinceLastReviewBanner: Banner } = await import("./ChangesSinceLastReviewBanner");

    render(
      <Banner
        priorReviewDateLabel="May 9, 2026"
        priorRunId="claims-intake-run-v1"
        currentRunId="customer-intake-modernization"
        copy={{
          netChangeLine: "+1 new findings",
          severityShiftLine: null,
        }}
      />,
    );

    fireEvent.click(screen.getByText(/Compared to your previous review/i));

    const link = screen.getByRole("link", { name: /view review change comparison/i });

    expect(link).toHaveAttribute(
      "href",
      "/insights/compare-two-reviews?priorRunId=claims-intake-run-v1&laterRunId=customer-intake-modernization",
    );
  });

  it("starts expanded when changesSinceLastReviewOpen=1 is present in search params", () => {
    changesSinceLastReviewSearch.value = "changesSinceLastReviewOpen=1";

    render(
      <ChangesSinceLastReviewBanner
        priorReviewDateLabel="May 9, 2026"
        priorRunId="prior-run"
        currentRunId="current-run"
        copy={{
          netChangeLine: "+1 new findings",
          severityShiftLine: null,
        }}
      />,
    );

    const banner = screen.getByTestId("changes-since-last-review-banner");

    expect(banner).toHaveAttribute("open");
    expect(screen.getByText("+1 new findings")).toBeVisible();
  });

  it("has no serious axe violations when expanded", async () => {
    const { container } = render(
      <ChangesSinceLastReviewBanner
        priorReviewDateLabel="Jan 1, 2026"
        priorRunId="left-id"
        currentRunId="right-id"
        copy={{
          netChangeLine: "+3 new findings",
          severityShiftLine: null,
        }}
      />,
    );

    fireEvent.click(screen.getByText(/Compared to your previous review/i));

    expect(await axe(container)).toHaveNoViolations();
  });
});
