import { describe, expect, it } from "vitest";

import { buildAgenticAiMcpPackDetailHref } from "./agentic-ai-mcp-pack-detail-href";

describe("buildAgenticAiMcpPackDetailHref", () => {
  it("builds pack detail path with reviewId query", () => {
    expect(
      buildAgenticAiMcpPackDetailHref(
        "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
        "run-review-42",
      ),
    ).toBe(
      "/governance/policy-packs/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee?reviewId=run-review-42",
    );
  });

  it("falls back to hub when pack id is empty", () => {
    expect(buildAgenticAiMcpPackDetailHref("   ", "run-1")).toBe("/governance/policy-packs");
  });
});