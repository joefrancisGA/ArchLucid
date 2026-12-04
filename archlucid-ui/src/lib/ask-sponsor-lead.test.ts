import { describe, expect, it } from "vitest";

import { splitBuyerAskSponsorLead } from "@/lib/ask-sponsor-lead";

describe("splitBuyerAskSponsorLead", () => {
  it("splits on the first sentence terminator when present", () => {
    const out = splitBuyerAskSponsorLead("First idea. Second idea.");

    expect(out.sentence).toBe("First idea.");
    expect(out.rest).toBe("Second idea.");
  });

  it("keeps the rest of a punctuation-free answer after the lead limit", () => {
    const lead = "x".repeat(260);

    expect(splitBuyerAskSponsorLead(`${lead} keep the evidence detail`)).toEqual({
      sentence: lead,
      rest: "keep the evidence detail",
    });
  });

  it("keeps a grapheme intact across the lead limit and retains it in the body", () => {
    const lead = "x".repeat(259);
    const detail = "👩🏽‍💻 confirms the next step";

    expect(splitBuyerAskSponsorLead(lead + detail)).toEqual({
      sentence: lead,
      rest: detail,
    });
  });

  it("returns the full trimmed span when no terminator exists", () => {
    const out = splitBuyerAskSponsorLead("  No terminator here ");

    expect(out.sentence).toBe("No terminator here");
    expect(out.rest).toBe("");
  });
});
