import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { renderMarketingAccessibilityMarkdownTable } from "./MarketingAccessibilityMarkdownTables";

describe("Markdown documentation tables", () => {
  it("preserves an empty response so the evidence remains under its own header", () => {
    render(renderMarketingAccessibilityMarkdownTable({
      key: 1,
      tableLines: [
        "| Control ID | Response | Evidence |",
        "| --- | --- | --- |",
        "  | QA-01 | | Evidence is stored separately. |  ",
      ],
      isHelp: true,
      isPrivacy: false,
      isCaiqSigResponse: true,
      isSecurityTrustHelp: false,
      isReviewGuideHelp: false,
      tableCaptionProp: "Documentation evidence",
      privacyTableOrdinal: 0,
      helpTableOrdinal: 1,
      currentPartLabel: "",
      currentSectionTitle: "",
      currentSubsectionTitle: "",
      tableTextClass: "",
      renderOptions: { linkMode: "help" },
    }));
    const headers = screen.getAllByRole("columnheader").map((cell) => cell.textContent?.trim());
    const cells = within(screen.getByRole("row", { name: /QA-01/ })).getAllByRole("cell");
    expect(headers).toEqual(["Control ID", "Response", "Evidence"]);
    expect(cells).toHaveLength(3);
    expect(cells[0]).toHaveTextContent("QA-01");
    expect(cells[1]).toBeEmptyDOMElement();
    expect(cells[2]).toHaveTextContent("Evidence is stored separately.");
  });
});
