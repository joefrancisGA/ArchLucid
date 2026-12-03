import { describe, expect, it } from "vitest";

import { estimateUploadSecondsRemaining, formatUploadEta } from "./format-upload-eta";

describe("format-upload-eta", () => {
  it("does not report finishing while bytes remain with less than a second estimated", () => {
    const eta = estimateUploadSecondsRemaining(5, 6, 0, 3_000);

    expect(eta).toBe(1);
    expect(formatUploadEta(eta)).toBe("About 1 second remaining");
  });

  it("estimates remaining seconds from throughput", () => {
    const started = 0;
    const now = 10_000;
    const eta = estimateUploadSecondsRemaining(500, 1000, started, now);

    expect(eta).toBe(10);
  });

  it("formats short and long ETAs", () => {
    expect(formatUploadEta(12)).toBe("About 12 seconds remaining");
    expect(formatUploadEta(90)).toBe("About 2 minutes remaining");
    expect(formatUploadEta(0)).toBe("Finishing…");
  });
});
