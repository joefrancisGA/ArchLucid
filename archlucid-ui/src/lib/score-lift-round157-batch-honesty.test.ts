import { describe, expect, it } from "vitest";

import { SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF, SECURENOW_RETURN_HOME_EMPTY_LIVE_WORK_LINE } from "@/lib/product-line/securenow-return-home-empty-copy";
import { SECURENOW_STICKINESS_NOT_USAGE_CLAIM } from "@/lib/product-line/securenow-stickiness";

describe("score lift round157 stickiness honesty", () => {
  it("keeps canonical return-home copy non-notification and honest", () => {
    expect(SECURENOW_RETURN_HOME_EMPTY_LIVE_WORK_LINE).toContain("No live unfinished work");
    expect(SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF).toBe("/administration/securenow-return-reasons");
    expect(SECURENOW_STICKINESS_NOT_USAGE_CLAIM).toBe("This is not a usage claim.");
  });
});
