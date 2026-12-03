import { describe, expect, it } from "vitest";

import { formatSignedRecordArtifactGeneratedTimestamp } from "./signed-record-artifact-generated-timestamp";

describe("formatSignedRecordArtifactGeneratedTimestamp", () => {
  it("returns ISO dateTime and display label for valid UTC input", () => {
    const formatted = formatSignedRecordArtifactGeneratedTimestamp("2026-07-01T12:00:00.000Z");

    expect(formatted).not.toBeNull();
    expect(formatted?.dateTime).toBe("2026-07-01T12:00:00.000Z");
    expect(formatted?.display.length).toBeGreaterThan(0);
  });

  it("returns null for empty input", () => {
    expect(formatSignedRecordArtifactGeneratedTimestamp("")).toBeNull();
  });

  it.each([
    "2026-07-01T00:30:00.000",
    "2026-06-30T20:30:00.000-04:00",
  ])("preserves the same instant in datetime2 and offset-bearing forms (%s)", (stored) => {
    const canonical = "2026-07-01T00:30:00.000Z";
    const expected = formatSignedRecordArtifactGeneratedTimestamp(canonical);

    expect(expected).not.toBeNull();
    if (expected === null) {
      throw new Error("Expected canonical timestamp to format to a non-null value");
    }

    expect(formatSignedRecordArtifactGeneratedTimestamp(stored)).toEqual({
      dateTime: canonical,
      display: expected.display,
    });
  });
});
