import { describe, expect, it } from "vitest";

import { sortPricingQuoteAgingRows, type PricingQuoteAgingRow } from "@/lib/pricing-quote-aging";

describe("sortPricingQuoteAgingRows", () => {
  it("puts the oldest requests first within the same status band", () => {
    const newer: PricingQuoteAgingRow = {
      id: "newer",
      createdUtc: "2026-01-02T06:00:00Z",
      ageHours: 26,
      breachStatus: "breach at 24h",
      workEmail: "quote@example.com",
      companyName: "Example",
      tierInterest: "Pro",
      status: "Open",
      firstResponseUtc: null,
      assignedOwner: null,
    };
    const older: PricingQuoteAgingRow = {
      ...newer,
      id: "older",
      createdUtc: "2026-01-02T00:00:00Z",
      ageHours: 32,
    };
    const rows = [newer, older];

    expect(sortPricingQuoteAgingRows(rows).map((row) => row.id)).toEqual(["older", "newer"]);
    expect(rows.map((row) => row.id)).toEqual(["newer", "older"]);
  });

  it("orders breach before warn before ok", () => {
    const rows: PricingQuoteAgingRow[] = [
      {
        id: "1",
        createdUtc: "2026-01-01T00:00:00Z",
        ageHours: 10,
        breachStatus: "ok",
        workEmail: "a@example.com",
        companyName: "A",
        tierInterest: "Team",
        status: "Open",
        firstResponseUtc: null,
        assignedOwner: null,
      },
      {
        id: "2",
        createdUtc: "2026-01-01T00:00:00Z",
        ageHours: 30,
        breachStatus: "breach at 24h",
        workEmail: "b@example.com",
        companyName: "B",
        tierInterest: "Pro",
        status: "Open",
        firstResponseUtc: null,
        assignedOwner: null,
      },
      {
        id: "3",
        createdUtc: "2026-01-01T00:00:00Z",
        ageHours: 20,
        breachStatus: "warn at 18h",
        workEmail: "c@example.com",
        companyName: "C",
        tierInterest: "Enterprise",
        status: "Open",
        firstResponseUtc: null,
        assignedOwner: null,
      },
    ];

    const sorted = sortPricingQuoteAgingRows(rows);

    expect(sorted.map((row) => row.breachStatus)).toEqual(["breach at 24h", "warn at 18h", "ok"]);
  });
});
