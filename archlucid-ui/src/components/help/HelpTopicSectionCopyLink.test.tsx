import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { HelpTopicSectionCopyLink } from "@/components/help/HelpTopicSectionCopyLink";

describe("HelpTopicSectionCopyLink (ASPECTS-FE-D-46109)", () => {
  it("does not bubble click events to a parent details summary", () => {
    const summaryToggle = vi.fn();

    render(
      <details
        onToggle={(event) => {
          summaryToggle(event.currentTarget.open);
        }}
      >
        <summary>
          Section title
          <HelpTopicSectionCopyLink sectionId="api-url" sectionTitle="API URL" />
        </summary>
      </details>,
    );

    fireEvent.click(screen.getByTestId("help-section-copy-link-api-url"));

    expect(summaryToggle).not.toHaveBeenCalled();
  });
});