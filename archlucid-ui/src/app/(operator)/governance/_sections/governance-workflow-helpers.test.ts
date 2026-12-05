import { describe, expect, it } from "vitest";

import { governanceApprovalCardTitle } from "./governance-workflow-helpers";

describe("governanceApprovalCardTitle", () => {
  it("does not split an emoji or accented grapheme in the truncated title", () => {
    const prefix = "a".repeat(116);
    const remainder = " after the visible boundary";

    for (const grapheme of ["🧭", "e\u0301", "👩‍💻"]) {
      expect(governanceApprovalCardTitle({ requestComment: prefix + grapheme + remainder })).toBe(prefix + "…");
    }
  });

  it("keeps short titles and the empty-comment fallback", () => {
    expect(governanceApprovalCardTitle({ requestComment: "  Architecture review  " })).toBe("Architecture review");
    expect(governanceApprovalCardTitle({ requestComment: null })).toBe("Approval request");
  });
});
