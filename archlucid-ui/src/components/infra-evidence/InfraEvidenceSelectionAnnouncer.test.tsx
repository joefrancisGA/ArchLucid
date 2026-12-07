import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { InfraEvidenceSelectionAnnouncer } from "./InfraEvidenceSelectionAnnouncer";

describe("Infrastructure evidence selection announcements", () => {
  it("clears a deselected result so reselecting it updates the same live region", () => {
    const message = "Review storage-account selected";
    const { rerender } = render(<InfraEvidenceSelectionAnnouncer message={message} />);
    const status = screen.getByRole("status");
    expect(status).toHaveTextContent(message);

    rerender(<InfraEvidenceSelectionAnnouncer message={null} />);
    expect(screen.getByRole("status")).toBe(status);
    expect(status).toBeEmptyDOMElement();

    rerender(<InfraEvidenceSelectionAnnouncer message={message} />);
    expect(status).toHaveTextContent(message);
  });
});
