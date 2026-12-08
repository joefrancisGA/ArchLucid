import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { RunDetailGovernanceCta } from "./RunDetailGovernanceCta";

describe("RunDetailGovernanceCta", () => {
  it("links to approval workflow with run id query param", () => {
    render(<RunDetailGovernanceCta runId="run-123" />);

    expect(screen.getByTestId("run-detail-governance-cta")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Submit for approval" })).toHaveAttribute(
      "href",
      "/governance/approval-queue?runId=run-123",
    );
  });

  it("demotes the button to outline when the summary header owns the primary CTA", () => {
    render(<RunDetailGovernanceCta runId="run-123" demoted />);

    const link = screen.getByRole("link", { name: "Submit for approval" });
    expect(link).toHaveClass("border");
    expect(link).not.toHaveClass("bg-[var(--al-primary-action-bg)]");
  });

  it("uses primary styling when not demoted", () => {
    render(<RunDetailGovernanceCta runId="run-123" />);

    const link = screen.getByRole("link", { name: "Submit for approval" });
    expect(link).toHaveClass("bg-[var(--al-primary-action-bg)]");
  });
});
