import { describe, expect, it } from "vitest";

import {
  buildSponsorRoiTrendCriticalBarAriaLabel,
  finiteSponsorRoiHistoryCount,
  isSponsorRoiTrendSimulatorOnlyPeriod,
  sponsorRoiTrendCriticalBarHeightPx,
  sponsorRoiTrendCriticalFindingsDisplay,
  sponsorRoiTrendCriticalFindingsForScale,
  sponsorRoiTrendSimulatorOnlyBadgeLabel,
} from "@/lib/sponsor/sponsor-roi-trend-history-point-display";

describe("sponsor-roi-trend-history-point-display", () => {
  it("shows a measured zero as zero in the critical trend and its accessible label", () => {
    const point = { criticalSecurityFindings: 0, realRunCount: 1, simulatorRunCount: 0, snapshotUtc: "2026-05-15T00:00:00Z" };

    expect(sponsorRoiTrendCriticalFindingsDisplay(point)).toBe("0");
    expect(buildSponsorRoiTrendCriticalBarAriaLabel(point, "May 26", true)).toBe("0 critical findings — May 26");
  });

  it("labels missing history counts as Not returned", () => {
    expect(finiteSponsorRoiHistoryCount(undefined)).toBeNull();
    expect(sponsorRoiTrendCriticalFindingsDisplay({ criticalSecurityFindings: undefined })).toBe("Not returned");
  });

  it.each([-1, 0.5, Number.MAX_SAFE_INTEGER + 1])(
    "does not treat invalid history count %s as measured",
    (value) => {
      expect(sponsorRoiTrendCriticalFindingsDisplay({ criticalSecurityFindings: value })).toBe("Not returned");
      expect(isSponsorRoiTrendSimulatorOnlyPeriod({ realRunCount: value, simulatorRunCount: 2 })).toBe(false);
    },
  );

  it("excludes missing critical counts from bar scale maximum", () => {
    expect(
      sponsorRoiTrendCriticalFindingsForScale([
        { criticalSecurityFindings: undefined },
        { criticalSecurityFindings: 4 },
      ]),
    ).toBe(4);
    expect(sponsorRoiTrendCriticalBarHeightPx({ criticalSecurityFindings: undefined }, 4)).toBe(8);
  });

  it("detects simulator-only periods only when counts are returned", () => {
    expect(
      isSponsorRoiTrendSimulatorOnlyPeriod({ realRunCount: 0, simulatorRunCount: 2 }),
    ).toBe(true);
    expect(
      isSponsorRoiTrendSimulatorOnlyPeriod({ realRunCount: undefined, simulatorRunCount: 2 }),
    ).toBe(false);
    expect(sponsorRoiTrendSimulatorOnlyBadgeLabel(false)).toBe("Simulator runs only");
  });

  it("builds operator aria labels with Not returned run counts", () => {
    expect(
      buildSponsorRoiTrendCriticalBarAriaLabel(
        {
          criticalSecurityFindings: 1,
          realRunCount: undefined,
          simulatorRunCount: 2,
          snapshotUtc: "2026-05-15T00:00:00Z",
        },
        "May 26",
        false,
      ),
    ).toContain("Not returned");
  });
});
