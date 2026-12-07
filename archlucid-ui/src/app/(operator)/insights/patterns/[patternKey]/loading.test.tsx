import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import PatternLibraryDetailLoading from "./loading";

describe("PatternLibraryDetailLoading", () => {
  it("uses the detail route for navHref when patternKey is present", async () => {
    const ui = await PatternLibraryDetailLoading({
      params: Promise.resolve({ patternKey: "private-endpoints-paas" }),
    });
    render(ui);

    expect(screen.getByTestId("pattern-library-detail-loading-shell")).toBeInTheDocument();
    expect(screen.getByTestId("pattern-library-detail-title")).toHaveTextContent("Pattern detail");
    expect(document.querySelector('[data-nav-href="/insights/patterns/private-endpoints-paas"]')).not.toBeNull();
    expect(document.querySelector('[data-nav-href="/insights/patterns"]')).toBeNull();
  });

  it("omits navHref when patternKey is blank", async () => {
    const ui = await PatternLibraryDetailLoading({
      params: Promise.resolve({ patternKey: "   " }),
    });
    render(ui);

    expect(document.querySelector("[data-nav-href]")).toBeNull();
  });
});