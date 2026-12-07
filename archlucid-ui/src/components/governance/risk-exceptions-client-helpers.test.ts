import { afterEach, describe, expect, it, vi } from "vitest";

import { toDatetimeLocalInputValue } from "@/components/governance/risk-exceptions-client-helpers";

describe("risk-exceptions-client-helpers (ASPECTS-FE-D-45872)", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("formats datetime-local values using local wall time getters", () => {
    const getFullYear = vi.spyOn(Date.prototype, "getFullYear");
    const getUTCFullYear = vi.spyOn(Date.prototype, "getUTCFullYear");

    expect(toDatetimeLocalInputValue("2026-06-09T15:30:00.000Z")).toBe("2026-06-09T15:30");
    expect(getFullYear).toHaveBeenCalled();
    expect(getUTCFullYear).not.toHaveBeenCalled();
  });
});