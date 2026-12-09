import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { GovernanceFindingsContinueLastViewedRow } from "./GovernanceFindingsContinueLastViewedRow";

describe("GovernanceFindingsContinueLastViewedRow", () => {
  it("renders continue row with scoped queue href when provided", () => {
    render(
      <GovernanceFindingsContinueLastViewedRow
        target={{
          findingId: "finding-1",
          title: "Private endpoint gap",
          reviewLabel: "Prod subscription review",
          href: "/architecture/reviews/run-1/findings/finding-1?runId=run-scope",
        }}
      />,
    );

    expect(screen.getByTestId("governance-findings-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getByTestId("governance-findings-continue-last-viewed-open")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-1/findings/finding-1?runId=run-scope",
    );
    expect(screen.getByText("Private endpoint gap")).toBeInTheDocument();
    expect(screen.getByText(/Prod subscription review/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open finding" })).toBeInTheDocument();
  });

  it("renders continue row with open link without queue scope", () => {
    render(
      <GovernanceFindingsContinueLastViewedRow
        target={{
          findingId: "finding-1",
          title: "Private endpoint gap",
          reviewLabel: "Recorded review",
          href: "/architecture/reviews/run-1/findings/finding-1",
        }}
      />,
    );

    expect(screen.getByTestId("governance-findings-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getByTestId("governance-findings-continue-last-viewed-open")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-1/findings/finding-1",
    );
  });
});
