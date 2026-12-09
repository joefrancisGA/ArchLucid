import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ProvenanceWayfinding } from "@/components/provenance/ProvenanceWayfinding";

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

describe("ProvenanceWayfinding", () => {
  it("renders back to review and contextual help", () => {
    render(<ProvenanceWayfinding reviewPackageHref="/architecture/reviews/demo-run" />);

    expect(screen.getByTestId("provenance-back-to-review")).toHaveAttribute(
      "href",
      "/architecture/reviews/demo-run",
    );
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
  });

  it("omits contextual help when hideContextualHelp is set", () => {
    render(<ProvenanceWayfinding reviewPackageHref="/architecture/reviews/demo-run" hideContextualHelp />);

    expect(screen.getByRole("link", { name: "Back to review" })).toHaveAttribute(
      "href",
      "/architecture/reviews/demo-run",
    );
    expect(screen.queryByTestId("page-contextual-help-button")).not.toBeInTheDocument();
  });
});
