import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { SecureNowScenarioWalksPageView } from "./SecureNowScenarioWalksPageView";

describe("SecureNowScenarioWalksPageView", () => {
  it("lists eight scenarios and links fixture paths to the public sample", () => {
    render(<SecureNowScenarioWalksPageView />);

    expect(screen.getByTestId("securenow-scenario-walks-page")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Eight scenarios" })).toBeInTheDocument();
    expect(screen.getByText("fixture-path-02")).toBeInTheDocument();
    expect(screen.getByText("fixture-path-03")).toBeInTheDocument();
    expect(screen.getByText("fixture-path-04")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-scenario-walks-time-to-value-next-step")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open fixture-path-02 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-02",
    );
    expect(screen.getByRole("link", { name: "Open fixture-path-03 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-03",
    );
    expect(screen.getByRole("link", { name: "Open fixture-path-04 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-04",
    );
  });
});
