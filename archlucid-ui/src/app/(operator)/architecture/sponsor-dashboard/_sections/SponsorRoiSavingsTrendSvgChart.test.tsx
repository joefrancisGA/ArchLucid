import { render } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { AMOUNT_NOT_RETURNED } from "@/lib/amount-display-copy";
import { SponsorRoiSavingsTrendSvgChart } from "./SponsorRoiSavingsTrendSvgChart";

describe("SponsorRoiSavingsTrendSvgChart", () => {
  it("matches snapshot for six monthly savings points", () => {
    const points = [
      { snapshotUtc: "2026-01-15T00:00:00Z", totalEstimatedUsdSavings: 2000 },
      { snapshotUtc: "2026-02-15T00:00:00Z", totalEstimatedUsdSavings: 4500 },
      { snapshotUtc: "2026-03-15T00:00:00Z", totalEstimatedUsdSavings: 3000 },
      { snapshotUtc: "2026-04-15T00:00:00Z", totalEstimatedUsdSavings: 8240 },
      { snapshotUtc: "2026-05-15T00:00:00Z", totalEstimatedUsdSavings: 6100 },
      { snapshotUtc: "2026-06-15T00:00:00Z", totalEstimatedUsdSavings: 7200 },
    ];

    const { container } = render(<SponsorRoiSavingsTrendSvgChart points={points} />);

    expect(container.querySelector('[data-testid="exec-roi-trend-svg-chart"]')).toBeTruthy();
    expect(container.querySelectorAll('[data-testid="exec-roi-trend-svg-bar"]')).toHaveLength(6);
    expect(container.firstChild).toMatchSnapshot();
  });

  it("plots losses below zero and does not draw a positive bar for a measured zero", () => {
    const { container } = render(
      <SponsorRoiSavingsTrendSvgChart points={[
        { snapshotUtc: "2026-01-15T00:00:00Z", totalEstimatedUsdSavings: -200 },
        { snapshotUtc: "2026-02-15T00:00:00Z", totalEstimatedUsdSavings: 0 },
        { snapshotUtc: "2026-03-15T00:00:00Z", totalEstimatedUsdSavings: 400 },
      ]} />,
    );
    const [loss, zero, gain] = [...container.querySelectorAll('[data-testid="exec-roi-trend-svg-bar"]')];

    expect(zero?.getAttribute("height")).toBe("0");
    const baselineY = Number(zero?.getAttribute("y"));
    expect(Number(loss?.getAttribute("y"))).toBeCloseTo(baselineY);
    expect(Number(loss?.getAttribute("height"))).toBeCloseTo(Number(gain?.getAttribute("height")) / 2);
    expect(Number(gain?.getAttribute("y")) + Number(gain?.getAttribute("height"))).toBeCloseTo(baselineY);
  });

  it("renders omitted savings as a zero-height bar instead of coercing to $0", () => {
    const { container } = render(
      <SponsorRoiSavingsTrendSvgChart
        points={[{ snapshotUtc: "2026-01-15T00:00:00Z", totalEstimatedUsdSavings: null, savingsTooltipSuffix: AMOUNT_NOT_RETURNED }]}
      />,
    );

    const bar = container.querySelector('[data-testid="exec-roi-trend-svg-bar"]');

    expect(bar).toBeTruthy();
    expect(bar?.getAttribute("height")).toBe("0");
  });
});
