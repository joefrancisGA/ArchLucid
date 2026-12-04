import { describe, expect, it } from "vitest";

import {
  formatCloudConnectionImportSuccessMessage,
  formatTier2ConnectionValidationPackageLine,
} from "./cloud-connection-import-success-message";

describe("formatCloudConnectionImportSuccessMessage", () => {
  it("states when resource count or architecture package identifier were not stored", () => {
    const message = formatCloudConnectionImportSuccessMessage("Validation", undefined, "");

    expect(message).toContain("Resource count was not stored.");
    expect(message).toContain("Architecture package identifier was not stored.");
    expect(message).not.toContain("undefined");
  });

  it.each([
    [0, "pkg-1", "Collection completed (0 resources imported as package pkg-1)."],
    [1, " pkg-1 ", "Collection completed (1 resource imported as package pkg-1)."],
    [2, " ", "Collection completed. 2 resources imported. Architecture package identifier was not stored."],
    [null, "pkg-1", "Collection completed. Package pkg-1. Resource count was not stored."],
    [undefined, "", "Collection completed. Resource count was not stored. Architecture package identifier was not stored."],
  ])("formats collection result count=%s and package=%s", (count, pkg, expected) => {
    expect(formatCloudConnectionImportSuccessMessage("Collection", count, pkg)).toBe(expected);
  });
});

describe("formatTier2ConnectionValidationPackageLine", () => {
  it("states when architecture package identifier or resource count were not stored", () => {
    const line = formatTier2ConnectionValidationPackageLine("Accepted.", null, null);

    expect(line).toBe("Accepted. Architecture package identifier was not stored. Resource count was not stored.");
  });

  it.each([
    [0, "pkg-2", "Accepted. Package pkg-2 with 0 resources."],
    [1, " pkg-2 ", "Accepted. Package pkg-2 with 1 resource."],
    [3, "", "Accepted. 3 resources imported. Architecture package identifier was not stored."],
    [undefined, "pkg-2", "Accepted. Package pkg-2. Resource count was not stored."],
  ])("formats hosted validation result count=%s and package=%s", (count, pkg, expected) => {
    expect(formatTier2ConnectionValidationPackageLine("Accepted.", count, pkg)).toBe(expected);
  });
});
