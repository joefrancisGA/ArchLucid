import { describe, expect, it } from "vitest";

import { formatSecureNowCitationRejectionDetail } from "./securenow-citation-rejection-detail";

describe("formatSecureNowCitationRejectionDetail", () => {
  it("treats allowed evidence refs case-insensitively when the rejection text uses mixed case", () => {
    expect(
      formatSecureNowCitationRejectionDetail(
        "Model cited Evidence:hop-1 which is not on this path.",
        ["evidence:hop-1"],
      ),
    ).toBeNull();
  });

  it("names a rejected ref when it is not on the allowed list", () => {
    expect(
      formatSecureNowCitationRejectionDetail("Model cited hop-99 which is not on this path.", ["evidence:hop-1"]),
    ).toContain("Rejected citation source: hop-99");
  });
});
